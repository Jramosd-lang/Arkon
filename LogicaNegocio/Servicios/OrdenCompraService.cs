using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class OrdenCompraService : IOrdenCompraService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public OrdenCompraService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<OrdenCompra>> ObtenerTodasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesCompra
                .AsNoTracking()
                .Include(o => o.Proveedor)
                .Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenCompra)
                    .ThenInclude(i => i.Variante)
                        .ThenInclude(v => v.Producto)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenCompra?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesCompra
                .AsNoTracking()
                .Include(o => o.Proveedor)
                .Include(o => o.Usuario)
                .Include(o => o.UbicacionDestino)
                .Include(o => o.ItemsOrdenCompra)
                    .ThenInclude(i => i.Variante)
                        .ThenInclude(v => v.Producto)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<OrdenCompra> CrearAsync(OrdenCompra orden)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            orden.FechaCreacion = DateTime.Now;
            orden.Numero = await GenerarNumeroAsync(context);
            context.OrdenesCompra.Add(orden);
            await context.SaveChangesAsync();
            return orden;
        }

        public async Task<OrdenCompra> ActualizarAsync(OrdenCompra orden)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var viejos = await context.ItemsOrdenCompra
                .Where(i => i.OrdenCompraId == orden.Id).ToListAsync();
            context.ItemsOrdenCompra.RemoveRange(viejos);
            foreach (var item in orden.ItemsOrdenCompra) item.Id = 0;
            context.OrdenesCompra.Update(orden);
            await context.SaveChangesAsync();
            return orden;
        }

        /// <summary>
        /// Registra la recepción de una OC en UNA sola transacción: entrada de stock +
        /// movimientos + CantidadRecibida + estado de la orden. Las cantidades se
        /// ajustan (clamp) al pendiente de cada ítem para impedir sobre-recepción.
        /// </summary>
        public async Task<OrdenCompra> RegistrarRecepcionAsync(
            int ordenId, IEnumerable<(int ItemId, int Cantidad)> recepciones, int usuarioId, string? observaciones = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var tx = await context.Database.BeginTransactionAsync();

            var orden = await context.OrdenesCompra
                .Include(o => o.ItemsOrdenCompra)
                    .ThenInclude(i => i.Variante)
                .FirstOrDefaultAsync(o => o.Id == ordenId)
                ?? throw new InvalidOperationException("La orden de compra no existe.");

            var recepcionesPorItem = recepciones.Where(r => r.Cantidad > 0).ToDictionary(r => r.ItemId, r => r.Cantidad);
            var obsRecepcion = $"Recepción OC {orden.Numero}" + (string.IsNullOrEmpty(observaciones) ? "" : $" · {observaciones}");

            foreach (var item in orden.ItemsOrdenCompra)
            {
                if (!recepcionesPorItem.TryGetValue(item.Id, out var solicitada)) continue;

                var pendiente = item.CantidadOrdenada - item.CantidadRecibida;
                var cantidad = Math.Min(solicitada, pendiente);
                if (cantidad <= 0) continue;

                var varianteId = item.VarianteId;
                // Preferir la existencia de la sede destino de la OC
                var existencia = await context.ExistenciasInventario.FirstOrDefaultAsync(
                    e => e.VarianteId == varianteId && e.UbicacionId == orden.UbicacionDestinoId);
                if (existencia is null)
                    existencia = await context.ExistenciasInventario.FirstOrDefaultAsync(e => e.VarianteId == varianteId);
                if (existencia is null)
                    throw new InvalidOperationException(
                        $"No existe registro de inventario para la variante {varianteId}. Cree la existencia antes de recibir.");

                existencia.CantidadDisponible += cantidad;
                existencia.FechaActualizacion  = DateTime.Now;

                context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = cantidad,
                    TipoMovimiento  = "entrada",
                    TipoReferencia  = "recepcion_compra",
                    Observaciones   = obsRecepcion,
                    UsuarioId       = usuarioId,
                    FechaMovimiento = DateTime.Now
                });

                item.CantidadRecibida += cantidad;
            }

            var todosCompletos = orden.ItemsOrdenCompra.All(i => i.CantidadRecibida >= i.CantidadOrdenada);
            var algunoRecibido = orden.ItemsOrdenCompra.Any(i => i.CantidadRecibida > 0);
            orden.Estado = todosCompletos ? "recibida"
                         : algunoRecibido ? "parcial"
                         : "pendiente";

            await context.SaveChangesAsync();
            await tx.CommitAsync();

            return await ObtenerPorIdAsync(ordenId) ?? orden;
        }

        public async Task CambiarEstadoAsync(int id, string estado)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesCompra.FindAsync(id);
            if (orden is null) return;
            orden.Estado = estado;
            await context.SaveChangesAsync();
        }

        public async Task<List<Proveedor>> ObtenerProveedoresAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Proveedores
                .AsNoTracking()
                .OrderBy(p => p.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Proveedor> CrearProveedorAsync(Proveedor proveedor)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            proveedor.FechaRegistro = DateTime.Now;
            proveedor.Codigo = await GenerarCodigoProveedorAsync(context);
            context.Proveedores.Add(proveedor);
            await context.SaveChangesAsync();
            return proveedor;
        }

        private static async Task<string> GenerarNumeroAsync(SistemaGestionContext context)
        {
            var max = await context.OrdenesCompra.MaxAsync(o => (int?)o.Id) ?? 0;
            return $"OC-{(max + 1):D4}";
        }

        private static async Task<string> GenerarCodigoProveedorAsync(SistemaGestionContext context)
        {
            var max = await context.Proveedores.MaxAsync(p => (int?)p.Id) ?? 0;
            return $"PRV-{(max + 1):D3}";
        }
    }
}
