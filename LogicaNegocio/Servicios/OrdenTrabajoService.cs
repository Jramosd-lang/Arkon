using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class OrdenTrabajoService : IOrdenTrabajoService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public OrdenTrabajoService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<OrdenTrabajo>> ObtenerTodosAsync(bool incluirCancelados = false)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => incluirCancelados || o.Estado != EstadoOrden.Cancelado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Include(o => o.ItemsOrdenTrabajo)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<List<OrdenTrabajo>> ObtenerPorClienteAsync(int clienteId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => o.ClienteId == clienteId && o.Estado != EstadoOrden.Cancelado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<OrdenTrabajo>> ObtenerPorEstadoAsync(string estado)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Where(o => o.Estado == estado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<OrdenTrabajo>> ObtenerHoyAsync()
        {
            return await ObtenerPorFechaAsync(DateTime.Today);
        }

        public async Task<List<OrdenTrabajo>> ObtenerPorFechaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var desde = fecha.Date;
            var hasta = desde.AddDays(1);
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => o.FechaCreacion >= desde && o.FechaCreacion < hasta && o.Estado != EstadoOrden.Cancelado)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo> CrearAsync(OrdenTrabajo orden)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            if (orden.TipoOrden != TipoOrden.Cotizacion)
                await ValidarStockAsync(context, orden);

            orden.FechaCreacion = DateTime.Now;
            orden.Numero = await GenerarNumeroOrdenAsync(context);
            context.OrdenesTrabajo.Add(orden);
            await context.SaveChangesAsync();

            if (orden.TipoOrden != TipoOrden.Cotizacion)
                await DescontarStockAsync(context, orden);

            return orden;
        }

        private static async Task ValidarStockAsync(SistemaGestionContext context, OrdenTrabajo orden)
        {
            var insuficientes = new List<string>();

            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                    variante = await context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

                if (variante is null)
                    variante = await context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                        .FirstOrDefaultAsync();

                if (variante is null) continue;

                var existencia = await context.ExistenciasInventario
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

        private static async Task DescontarStockAsync(SistemaGestionContext context, OrdenTrabajo orden)
        {
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                    variante = await context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

                if (variante is null)
                    variante = await context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                        .FirstOrDefaultAsync();

                if (variante is null) continue;

                var existencia = await context.ExistenciasInventario
                    .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);

                if (existencia is null) continue;

                context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = item.Cantidad,
                    TipoMovimiento  = "salida",
                    TipoReferencia  = "orden_trabajo",
                    Observaciones   = $"Venta {orden.Numero} - {item.Descripcion}",
                    UsuarioId       = orden.UsuarioId,
                    FechaMovimiento = DateTime.Now
                });

                existencia.CantidadDisponible -= item.Cantidad;
                existencia.FechaActualizacion  = DateTime.Now;
            }
            await context.SaveChangesAsync();
        }

        private static async Task RestaurarStockAsync(SistemaGestionContext context, OrdenTrabajo orden)
        {
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                VarianteProducto? variante = null;
                if (item.VarianteProductoId.HasValue)
                    variante = await context.VariantesProductos
                        .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

                if (variante is null)
                    variante = await context.VariantesProductos
                        .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                        .FirstOrDefaultAsync();

                if (variante is null) continue;

                var existencia = await context.ExistenciasInventario
                    .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);

                if (existencia is null) continue;

                context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = item.Cantidad,
                    TipoMovimiento  = "entrada",
                    TipoReferencia  = "cancelacion",
                    Observaciones   = $"Cancelación {orden.Numero} - {item.Descripcion}",
                    UsuarioId       = orden.UsuarioId,
                    FechaMovimiento = DateTime.Now
                });

                existencia.CantidadDisponible += item.Cantidad;
                existencia.FechaActualizacion  = DateTime.Now;
            }
        }

        public async Task<OrdenTrabajo> ActualizarAsync(OrdenTrabajo orden)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            // Detach any cached version
            var tracked = context.ChangeTracker.Entries<OrdenTrabajo>()
                .FirstOrDefault(e => e.Entity.Id == orden.Id);
            if (tracked != null) tracked.State = EntityState.Detached;

            // Replace items: delete old, insert new
            var itemsViejos = await context.ItemsOrdenTrabajo
                .Where(i => i.OrdenTrabajoId == orden.Id)
                .ToListAsync();

            // Ajuste de stock por delta (solo órdenes que descontaron stock al crearse):
            // la edición debe compensar la diferencia entre ítems viejos y nuevos.
            if (orden.TipoOrden != TipoOrden.Cotizacion && orden.TipoOrden != null)
                await AjustarStockEdicionAsync(context, orden, itemsViejos);

            // Ensure new items have no stale IDs
            foreach (var item in orden.ItemsOrdenTrabajo)
                item.Id = 0;

            context.OrdenesTrabajo.Update(orden);
            await context.SaveChangesAsync();
            return orden;
        }

        private static async Task<ExistenciaInventario?> ResolverExistenciaAsync(
            SistemaGestionContext context, ItemOrdenTrabajo item)
        {
            if (item.ProductoId is null) return null;

            VarianteProducto? variante = null;
            if (item.VarianteProductoId.HasValue)
                variante = await context.VariantesProductos
                    .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);

            if (variante is null)
                variante = await context.VariantesProductos
                    .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                    .FirstOrDefaultAsync();

            if (variante is null) return null;

            return await context.ExistenciasInventario
                .FirstOrDefaultAsync(e => e.VarianteId == variante.Id);
        }

        private static async Task AjustarStockEdicionAsync(
            SistemaGestionContext context, OrdenTrabajo orden, List<ItemOrdenTrabajo> itemsViejos)
        {
            var cantidadesViejas = new Dictionary<int, int>();
            foreach (var item in itemsViejos)
            {
                var existencia = await ResolverExistenciaAsync(context, item);
                if (existencia is null) continue;
                cantidadesViejas.TryGetValue(existencia.Id, out var qty);
                cantidadesViejas[existencia.Id] = qty + item.Cantidad;
            }

            var cantidadesNuevas = new Dictionary<int, (int qty, string desc, int? usuarioId)>();
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                var existencia = await ResolverExistenciaAsync(context, item);
                if (existencia is null) continue;
                var (qty, _, _) = cantidadesNuevas.TryGetValue(existencia.Id, out var prev) ? prev : (0, "", null);
                cantidadesNuevas[existencia.Id] = (qty + item.Cantidad, item.Descripcion ?? "", orden.UsuarioId);
            }

            var ajustes = new List<(ExistenciaInventario existencia, int delta, string desc)>();
            foreach (var existenciaId in cantidadesViejas.Keys.Union(cantidadesNuevas.Keys))
            {
                cantidadesViejas.TryGetValue(existenciaId, out var viejo);
                var nuevo = cantidadesNuevas.TryGetValue(existenciaId, out var n) ? n.qty : 0;
                var delta = nuevo - viejo;
                if (delta == 0) continue;
                var existencia = await context.ExistenciasInventario.FindAsync(existenciaId);
                if (existencia is null) continue;
                ajustes.Add((existencia, delta, cantidadesNuevas.TryGetValue(existenciaId, out var info) ? info.desc : ""));
            }

            if (ajustes.Count == 0) return;

            var faltantes = ajustes
                .Where(a => a.delta > 0 && a.existencia.CantidadDisponible < a.delta)
                .Select(a => $"{a.desc}: disponible {a.existencia.CantidadDisponible}, requerido {a.delta}")
                .ToList();
            if (faltantes.Count > 0)
                throw new InvalidOperationException(
                    "Stock insuficiente para editar la orden: " + string.Join("; ", faltantes));

            foreach (var (existencia, delta, desc) in ajustes)
            {
                context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = existencia.Id,
                    Cantidad        = Math.Abs(delta),
                    TipoMovimiento  = delta < 0 ? "entrada" : "salida",
                    TipoReferencia  = "edicion_orden",
                    Observaciones   = $"Edición {orden.Numero} - {desc}",
                    UsuarioId       = orden.UsuarioId,
                    FechaMovimiento = DateTime.Now
                });

                existencia.CantidadDisponible -= delta;
                existencia.FechaActualizacion  = DateTime.Now;
            }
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
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesTrabajo
                .Include(o => o.ItemsOrdenTrabajo)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (orden is null) return;

            if (_transicionesValidas.TryGetValue(orden.Estado ?? "", out var permitidos)
                && !permitidos.Contains(nuevoEstado))
                throw new InvalidOperationException(
                    $"Transición inválida: {orden.Estado} → {nuevoEstado}.");

            var estadoAnterior = orden.Estado;
            orden.Estado = nuevoEstado;
            if (nuevoEstado == EstadoOrden.Entregado)
                orden.FechaEntrega = DateTime.Now;

            // Cancelar una orden que descontó stock debe devolverlo
            if (nuevoEstado == EstadoOrden.Cancelado
                && estadoAnterior != EstadoOrden.Cancelado
                && orden.TipoOrden != TipoOrden.Cotizacion)
                await RestaurarStockAsync(context, orden);

            await context.SaveChangesAsync();
        }

        public async Task EliminarAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesTrabajo
                .Include(o => o.ItemsOrdenTrabajo)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (orden is null) return;

            var yaEstabaCancelada = orden.Estado == EstadoOrden.Cancelado;
            orden.Estado = EstadoOrden.Cancelado;

            if (!yaEstabaCancelada && orden.TipoOrden != TipoOrden.Cotizacion)
                await RestaurarStockAsync(context, orden);

            await context.SaveChangesAsync();
        }

        public async Task<PagoOrden> RegistrarPagoAsync(int ordenId, decimal monto, string metodoPago, int usuarioId, string? observaciones = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesTrabajo.FindAsync(ordenId)
                ?? throw new InvalidOperationException("La orden no existe.");
            if (orden.TipoOrden == TipoOrden.Cotizacion)
                throw new InvalidOperationException("Una cotización no registra pagos.");
            if (monto <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero.");

            var total = orden.TotalMonto ?? 0m;
            var yaPagado = await context.PagosOrden
                .Where(p => p.OrdenTrabajoId == ordenId)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
            if (yaPagado + monto > total)
                throw new InvalidOperationException(
                    $"El pago excede el saldo pendiente. Total $ {total:N0}, ya pagado $ {yaPagado:N0}, saldo $ {(total - yaPagado):N0}.");

            var pago = new PagoOrden
            {
                OrdenTrabajoId = ordenId,
                Fecha = DateTime.Now,
                Monto = monto,
                MetodoPago = metodoPago,
                UsuarioId = usuarioId,
                Observaciones = observaciones
            };
            context.PagosOrden.Add(pago);
            await context.SaveChangesAsync();
            return pago;
        }

        public async Task<List<PagoOrden>> ObtenerPagosAsync(int ordenId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.PagosOrden
                .AsNoTracking()
                .Where(p => p.OrdenTrabajoId == ordenId)
                .OrderBy(p => p.Fecha)
                .ToListAsync();
        }

        public async Task<decimal> ObtenerSaldoPendienteAsync(int ordenId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var total = await context.OrdenesTrabajo
                .Where(o => o.Id == ordenId)
                .Select(o => o.TotalMonto ?? 0m)
                .FirstOrDefaultAsync();
            var pagado = await context.PagosOrden
                .Where(p => p.OrdenTrabajoId == ordenId)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
            return Math.Max(total - pagado, 0m);
        }

        private static async Task<string> GenerarNumeroOrdenAsync(SistemaGestionContext context)
        {
            var ultimo = await context.OrdenesTrabajo
                .OrderByDescending(o => o.Id)
                .Select(o => o.Id)
                .FirstOrDefaultAsync();
            return $"OT-{(ultimo + 1):D6}";
        }
    }
}
