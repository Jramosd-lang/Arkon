using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class InventarioService : IInventarioService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public InventarioService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<ExistenciaInventario>> ObtenerExistenciasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ExistenciasInventario
                .AsNoTracking()
                .Include(e => e.Variante)
                    .ThenInclude(v => v.Producto)
                        .ThenInclude(p => p.Categoria)
                .Include(e => e.Ubicacion)
                .OrderBy(e => e.Variante.Producto.Nombre)
                .ToListAsync();
        }

        /// <summary>Stock agregado por producto (suma de todas las variantes y sedes) en SQL.</summary>
        public async Task<Dictionary<int, int>> ObtenerStockPorProductoAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ExistenciasInventario
                .Include(e => e.Variante)
                .GroupBy(e => e.Variante!.ProductoId)
                .Select(g => new { ProductoId = g.Key, Total = g.Sum(x => x.CantidadDisponible) })
                .ToDictionaryAsync(x => x.ProductoId, x => x.Total);
        }

        /// <summary>Variantes activas con su producto — para formularios de compra sin cargar toda la tabla de existencias.</summary>
        public async Task<List<VarianteProducto>> ObtenerVariantesActivasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.VariantesProductos
                .AsNoTracking()
                .Include(v => v.Producto)
                .Where(v => v.Estado == Estado.Activo)
                .OrderBy(v => v.Producto.Nombre)
                .ToListAsync();
        }

        /// <summary>Id de la sede principal (primera ubicación registrada) sin cargar existencias.</summary>
        public async Task<int> ObtenerUbicacionPrincipalIdAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var conExistencias = await context.ExistenciasInventario
                .AsNoTracking()
                .Select(e => e.UbicacionId)
                .FirstOrDefaultAsync();
            if (conExistencias != 0) return conExistencias;
            var cualquiera = await context.Ubicaciones
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync();
            return cualquiera ?? 1;
        }

        public async Task<ExistenciaInventario?> ObtenerPorVarianteAsync(int varianteId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ExistenciasInventario
                .AsNoTracking()
                .Include(e => e.Variante)
                .Include(e => e.Ubicacion)
                .FirstOrDefaultAsync(e => e.VarianteId == varianteId);
        }

        public async Task<List<ExistenciaInventario>> ObtenerBajoStockAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ExistenciasInventario
                .AsNoTracking()
                .Include(e => e.Variante)
                    .ThenInclude(v => v.Producto)
                .Where(e => e.StockMinimo.HasValue
                         && e.CantidadDisponible <= e.StockMinimo.Value)
                .OrderBy(e => e.CantidadDisponible)
                .ToListAsync();
        }

        public async Task RegistrarMovimientoAsync(MovimientoInventario movimiento)
        {
            if (movimiento.Cantidad <= 0)
                throw new InvalidOperationException("La cantidad del movimiento debe ser mayor que cero.");
            if (movimiento.TipoMovimiento is not TipoMovimiento.Entrada and not TipoMovimiento.Salida)
                throw new InvalidOperationException("El tipo de movimiento debe ser entrada o salida.");

            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            movimiento.FechaMovimiento = DateTime.Now;

            var existencia = await context.ExistenciasInventario.FindAsync(movimiento.ExistenciaId);
            if (existencia is null)
                throw new InvalidOperationException("La existencia de inventario indicada no existe.");

                var cantidadAnterior = existencia.CantidadDisponible;
                var esSalida = movimiento.TipoMovimiento == TipoMovimiento.Salida;
                if (esSalida && existencia.CantidadDisponible < movimiento.Cantidad)
                    throw new InvalidOperationException(
                        $"Stock insuficiente: disponible {existencia.CantidadDisponible}, solicitado {movimiento.Cantidad}.");

                existencia.CantidadDisponible += esSalida ? -movimiento.Cantidad : movimiento.Cantidad;
                if (!esSalida && existencia.StockMaximo.HasValue
                    && existencia.CantidadDisponible > existencia.StockMaximo.Value)
                    throw new InvalidOperationException($"El ajuste supera el stock máximo de {existencia.StockMaximo.Value}.");
                existencia.FechaActualizacion  = DateTime.Now;
                context.LogEventos.Add(new LogEvento
                {
                    FechaHora = DateTime.Now,
                    Categoria = "Inventario",
                    Mensaje = $"Ajuste de inventario {movimiento.TipoMovimiento}",
                    Detalle = $"Existencia #{existencia.Id}: {cantidadAnterior} → {existencia.CantidadDisponible}",
                    UsuarioId = movimiento.UsuarioId
                });
            context.MovimientosInventario.Add(movimiento);
            await context.SaveChangesAsync();
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        public async Task<List<MovimientoInventario>> ObtenerMovimientosAsync(int existenciaId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            // Historial acotado: una variante rotativa puede acumular miles de movimientos
            return await context.MovimientosInventario
                .AsNoTracking()
                .Include(m => m.Usuario)
                .Where(m => m.ExistenciaId == existenciaId)
                .OrderByDescending(m => m.FechaMovimiento)
                .Take(200)
                .ToListAsync();
        }

        public async Task AjustarStockAsync(int existenciaId, int cantidad, string tipoMovimiento, int usuarioId, string? observaciones = null)
        {
            var movimiento = new MovimientoInventario
            {
                ExistenciaId = existenciaId,
                Cantidad = Math.Abs(cantidad),
                TipoMovimiento = tipoMovimiento,
                UsuarioId = usuarioId,
                Observaciones = observaciones,
                FechaMovimiento = DateTime.Now
            };

            await RegistrarMovimientoAsync(movimiento);
        }

        public async Task ActualizarLimitesAsync(int existenciaId, int? stockMinimo, int? stockMaximo)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var existencia = await context.ExistenciasInventario.FindAsync(existenciaId);
            if (existencia is null) return;
            existencia.StockMinimo = stockMinimo;
            existencia.StockMaximo = stockMaximo;
            await context.SaveChangesAsync();
        }
    }
}
