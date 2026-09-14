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
            await using var context = await _contextFactory.CreateDbContextAsync();
            movimiento.FechaMovimiento = DateTime.Now;

            var existencia = await context.ExistenciasInventario.FindAsync(movimiento.ExistenciaId);
            if (existencia is not null)
            {
                var esSalida = movimiento.TipoMovimiento != "entrada";
                if (esSalida && existencia.CantidadDisponible < movimiento.Cantidad)
                    throw new InvalidOperationException(
                        $"Stock insuficiente: disponible {existencia.CantidadDisponible}, solicitado {movimiento.Cantidad}.");

                existencia.CantidadDisponible += esSalida ? -movimiento.Cantidad : movimiento.Cantidad;
                existencia.FechaActualizacion  = DateTime.Now;
            }

            context.MovimientosInventario.Add(movimiento);
            await context.SaveChangesAsync();
        }

        public async Task<List<MovimientoInventario>> ObtenerMovimientosAsync(int existenciaId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.MovimientosInventario
                .AsNoTracking()
                .Include(m => m.Usuario)
                .Where(m => m.ExistenciaId == existenciaId)
                .OrderByDescending(m => m.FechaMovimiento)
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
