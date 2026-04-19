using AccesoDatos.Contexto;
using Entidades;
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
                .Where(o => o.ClienteId == clienteId)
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
            return await _context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => o.FechaCreacion.Date == hoy)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo> CrearAsync(OrdenTrabajo orden)
        {
            orden.FechaCreacion = DateTime.UtcNow;
            orden.Numero = await GenerarNumeroOrdenAsync();
            _context.OrdenesTrabajo.Add(orden);
            await _context.SaveChangesAsync();

            // Descontar stock si es venta/encargo (no cotización) y los items tienen ProductoId
            if (orden.TipoOrden != "cotizacion")
            {
                await DescontarStockAsync(orden);
            }

            return orden;
        }

        private async Task DescontarStockAsync(OrdenTrabajo orden)
        {
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                // Preferir variante explícita del item; si no, primera activa del producto
                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                {
                    variante = await _context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);
                }
                if (variante is null)
                {
                    variante = await _context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == "activo")
                        .FirstOrDefaultAsync();
                }

                if (variante is null) continue;

                // Buscar existencia de esa variante
                var existencia = await _context.ExistenciasInventario
                    .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);

                if (existencia is null) continue;

                // Registrar movimiento de salida
                var movimiento = new MovimientoInventario
                {
                    ExistenciaId = existencia.Id,
                    Cantidad = item.Cantidad,
                    TipoMovimiento = "salida",
                    TipoReferencia = "orden_trabajo",
                    Observaciones = $"Venta {orden.Numero} - {item.Descripcion}",
                    UsuarioId = orden.UsuarioId,
                    FechaMovimiento = DateTime.UtcNow
                };
                _context.MovimientosInventario.Add(movimiento);

                existencia.CantidadDisponible -= item.Cantidad;
                if (existencia.CantidadDisponible < 0) existencia.CantidadDisponible = 0;
                existencia.FechaActualizacion = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync();
        }

        public async Task<OrdenTrabajo> ActualizarAsync(OrdenTrabajo orden)
        {
            var tracked = _context.ChangeTracker.Entries<OrdenTrabajo>()
                .FirstOrDefault(e => e.Entity.Id == orden.Id);
            if (tracked != null) tracked.State = EntityState.Detached;

            _context.OrdenesTrabajo.Update(orden);
            await _context.SaveChangesAsync();
            return orden;
        }

        public async Task CambiarEstadoAsync(int id, string nuevoEstado)
        {
            var orden = await _context.OrdenesTrabajo.FindAsync(id);
            if (orden is null) return;
            orden.Estado = nuevoEstado;
            if (nuevoEstado == "entregado")
                orden.FechaEntrega = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task EliminarAsync(int id)
        {
            var orden = await _context.OrdenesTrabajo.FindAsync(id);
            if (orden is null) return;
            _context.OrdenesTrabajo.Remove(orden);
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
