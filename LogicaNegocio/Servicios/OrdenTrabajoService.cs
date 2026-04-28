using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class OrdenTrabajoService : IOrdenTrabajoService
    {
        private readonly SistemaGestionContext _context;

        public OrdenTrabajoService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<OrdenTrabajo>> ObtenerTodosAsync()
        {
            return await _context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => o.Estado != EstadoOrden.Cancelado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo?> ObtenerPorIdAsync(int id)
        {
            return await _context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenTrabajo)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<List<OrdenTrabajo>> ObtenerPorClienteAsync(int clienteId)
        {
            return await _context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => o.ClienteId == clienteId && o.Estado != EstadoOrden.Cancelado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<OrdenTrabajo>> ObtenerPorEstadoAsync(string estado)
        {
            return await _context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Where(o => o.Estado == estado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<OrdenTrabajo>> ObtenerHoyAsync()
        {
            var hoy = DateTime.UtcNow.Date;
            var manana = hoy.AddDays(1);
            return await _context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => o.FechaCreacion >= hoy && o.FechaCreacion < manana && o.Estado != EstadoOrden.Cancelado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo> CrearAsync(OrdenTrabajo orden)
        {
            if (orden.TipoOrden != TipoOrden.Cotizacion)
                await ValidarStockAsync(orden);

            orden.FechaCreacion = DateTime.UtcNow;
            orden.Numero = await GenerarNumeroOrdenAsync();
            _context.OrdenesTrabajo.Add(orden);
            await _context.SaveChangesAsync();

            if (orden.TipoOrden != TipoOrden.Cotizacion)
                await DescontarStockAsync(orden);

            return orden;
        }

        private async Task ValidarStockAsync(OrdenTrabajo orden)
        {
            var insuficientes = new List<string>();

            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                    variante = await _context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

                if (variante is null)
                    variante = await _context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                        .FirstOrDefaultAsync();

                if (variante is null) continue;

                var existencia = await _context.ExistenciasInventario
                    .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);

                if (existencia is null) continue;

                if (existencia.CantidadDisponible < item.Cantidad)
                    insuficientes.Add(
                        $"{item.Descripcion}: disponible {existencia.CantidadDisponible}, solicitado {item.Cantidad}");
            }

            if (insuficientes.Count > 0)
                throw new InvalidOperationException(
                    "Stock insuficiente para: " + string.Join("; ", insuficientes));
        }

        private async Task DescontarStockAsync(OrdenTrabajo orden)
        {
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                    variante = await _context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

                if (variante is null)
                    variante = await _context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                        .FirstOrDefaultAsync();

                if (variante is null) continue;

                var existencia = await _context.ExistenciasInventario
                    .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);

                if (existencia is null) continue;

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = item.Cantidad,
                    TipoMovimiento  = "salida",
                    TipoReferencia  = "orden_trabajo",
                    Observaciones   = $"Venta {orden.Numero} - {item.Descripcion}",
                    UsuarioId       = orden.UsuarioId,
                    FechaMovimiento = DateTime.UtcNow
                });

                existencia.CantidadDisponible -= item.Cantidad;
                existencia.FechaActualizacion  = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync();
        }

        private async Task RestaurarStockAsync(OrdenTrabajo orden)
        {
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                    variante = await _context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

                if (variante is null)
                    variante = await _context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                        .FirstOrDefaultAsync();

                if (variante is null) continue;

                var existencia = await _context.ExistenciasInventario
                    .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);

                if (existencia is null) continue;

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = item.Cantidad,
                    TipoMovimiento  = "entrada",
                    TipoReferencia  = "cancelacion",
                    Observaciones   = $"Cancelación {orden.Numero} - {item.Descripcion}",
                    UsuarioId       = orden.UsuarioId,
                    FechaMovimiento = DateTime.UtcNow
                });

                existencia.CantidadDisponible += item.Cantidad;
                existencia.FechaActualizacion  = DateTime.UtcNow;
            }
        }

        public async Task<OrdenTrabajo> ActualizarAsync(OrdenTrabajo orden)
        {
            // Detach any cached version
            var tracked = _context.ChangeTracker.Entries<OrdenTrabajo>()
                .FirstOrDefault(e => e.Entity.Id == orden.Id);
            if (tracked != null) tracked.State = EntityState.Detached;

            // Replace items: delete old, insert new
            var itemsViejos = await _context.ItemsOrdenTrabajo
                .Where(i => i.OrdenTrabajoId == orden.Id)
                .ToListAsync();
            _context.ItemsOrdenTrabajo.RemoveRange(itemsViejos);

            // Ensure new items have no stale IDs
            foreach (var item in orden.ItemsOrdenTrabajo)
                item.Id = 0;

            _context.OrdenesTrabajo.Update(orden);
            await _context.SaveChangesAsync();
            return orden;
        }

        private static readonly Dictionary<string, HashSet<string>> _transicionesValidas = new()
        {
            [EstadoOrden.Pendiente]  = new() { EstadoOrden.EnProceso, EstadoOrden.Cancelado },
            [EstadoOrden.EnProceso]  = new() { EstadoOrden.Completado, EstadoOrden.Entregado, EstadoOrden.Cancelado },
            [EstadoOrden.Completado] = new() { EstadoOrden.Entregado, EstadoOrden.Cancelado },
            [EstadoOrden.Entregado]  = new(),
            [EstadoOrden.Cancelado]  = new(),
            [EstadoOrden.Cotizacion] = new() { EstadoOrden.Convertida, EstadoOrden.Expirada, EstadoOrden.Cancelado },
            [EstadoOrden.Convertida] = new(),
            [EstadoOrden.Expirada]   = new(),
        };

        public async Task CambiarEstadoAsync(int id, string nuevoEstado)
        {
            var orden = await _context.OrdenesTrabajo.FindAsync(id);
            if (orden is null) return;

            if (_transicionesValidas.TryGetValue(orden.Estado ?? "", out var permitidos)
                && !permitidos.Contains(nuevoEstado))
                throw new InvalidOperationException(
                    $"Transición inválida: {orden.Estado} → {nuevoEstado}.");

            orden.Estado = nuevoEstado;
            if (nuevoEstado == EstadoOrden.Entregado)
                orden.FechaEntrega = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task EliminarAsync(int id)
        {
            var orden = await _context.OrdenesTrabajo
                .Include(o => o.ItemsOrdenTrabajo)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (orden is null) return;

            var yaEstabaCancelada = orden.Estado == EstadoOrden.Cancelado;
            orden.Estado = EstadoOrden.Cancelado;

            if (!yaEstabaCancelada && orden.TipoOrden != TipoOrden.Cotizacion)
                await RestaurarStockAsync(orden);

            await _context.SaveChangesAsync();
        }

        private async Task<string> GenerarNumeroOrdenAsync()
        {
            var ultimo = await _context.OrdenesTrabajo
                .OrderByDescending(o => o.Id)
                .Select(o => o.Id)
                .FirstOrDefaultAsync();
            return $"OT-{(ultimo + 1):D6}";
        }
    }
}
