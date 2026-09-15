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

        private static async Task<VarianteProducto?> ResolverVarianteAsync(
            SistemaGestionContext context, ItemOrdenTrabajo item)
        {
            if (item.ProductoId is null) return null;

            if (item.VarianteProductoId.HasValue)
            {
                var porId = await context.VariantesProductos
                    .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);
                if (porId is not null) return porId;
            }

            return await context.VariantesProductos
                .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                .FirstOrDefaultAsync();
        }

        private static async Task<List<ExistenciaInventario>> ObtenerExistenciasVarianteAsync(
            SistemaGestionContext context, int varianteId)
        {
            // Multi-sede: TODAS las filas de la variante, una por ubicación
            return await context.ExistenciasInventario
                .Where(e => e.VarianteId == varianteId)
                .OrderBy(e => e.Id)
                .ToListAsync();
        }

        private static async Task ValidarStockAsync(SistemaGestionContext context, OrdenTrabajo orden)
        {
            var insuficientes = new List<string>();

            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                var variante = await ResolverVarianteAsync(context, item);
                if (variante is null) continue;

                var filas = await ObtenerExistenciasVarianteAsync(context, variante.Id);
                if (filas.Count == 0) continue;

                // Agregado multi-sede: el UI muestra la suma; el servicio valida lo mismo
                var disponible = filas.Sum(f => f.CantidadDisponible);
                if (disponible < item.Cantidad)
                    insuficientes.Add(
                        $"{item.Descripcion}: disponible {disponible}, solicitado {item.Cantidad}");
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

                var variante = await ResolverVarianteAsync(context, item);
                if (variante is null) continue;

                var filas = (await ObtenerExistenciasVarianteAsync(context, variante.Id))
                    .OrderByDescending(f => f.CantidadDisponible)
                    .ThenBy(f => f.Id)
                    .ToList();

                // Distribuye el consumo entre sedes: primero la que más stock tiene
                var restante = item.Cantidad;
                foreach (var fila in filas)
                {
                    if (restante <= 0) break;
                    var tomar = Math.Min(fila.CantidadDisponible, restante);
                    if (tomar <= 0) continue;

                    context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ExistenciaId    = fila.Id,
                        Cantidad        = tomar,
                        TipoMovimiento  = "salida",
                        TipoReferencia  = "orden_trabajo",
                        Observaciones   = $"Venta {orden.Numero} - {item.Descripcion}",
                        UsuarioId       = orden.UsuarioId,
                        FechaMovimiento = DateTime.Now
                    });

                    fila.CantidadDisponible -= tomar;
                    fila.FechaActualizacion  = DateTime.Now;
                    restante -= tomar;
                }
            }
            await context.SaveChangesAsync();
        }

        private static async Task RestaurarStockAsync(SistemaGestionContext context, OrdenTrabajo orden)
        {
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null) continue;

                var variante = await ResolverVarianteAsync(context, item);
                if (variante is null) continue;

                var fila = (await ObtenerExistenciasVarianteAsync(context, variante.Id))
                    .OrderBy(f => f.Id)
                    .FirstOrDefault();
                if (fila is null) continue;

                context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ExistenciaId    = fila.Id,
                    Cantidad        = item.Cantidad,
                    TipoMovimiento  = "entrada",
                    TipoReferencia  = "cancelacion",
                    Observaciones   = $"Cancelación {orden.Numero} - {item.Descripcion}",
                    UsuarioId       = orden.UsuarioId,
                    FechaMovimiento = DateTime.Now
                });

                fila.CantidadDisponible += item.Cantidad;
                fila.FechaActualizacion  = DateTime.Now;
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

        private static async Task AjustarStockEdicionAsync(
            SistemaGestionContext context, OrdenTrabajo orden, List<ItemOrdenTrabajo> itemsViejos)
        {
            // Delta agregado POR VARIANTE (no por fila): consistente con lo que
            // muestra el UI multi-sede.
            var cantidadesViejas = new Dictionary<int, int>();
            foreach (var item in itemsViejos)
            {
                var variante = await ResolverVarianteAsync(context, item);
                if (variante is null) continue;
                cantidadesViejas.TryGetValue(variante.Id, out var qty);
                cantidadesViejas[variante.Id] = qty + item.Cantidad;
            }

            var cantidadesNuevas = new Dictionary<int, int>();
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                var variante = await ResolverVarianteAsync(context, item);
                if (variante is null) continue;
                cantidadesNuevas.TryGetValue(variante.Id, out var qty);
                cantidadesNuevas[variante.Id] = qty + item.Cantidad;
            }

            var deltas = new List<(int varianteId, int delta)>();
            foreach (var varianteId in cantidadesViejas.Keys.Union(cantidadesNuevas.Keys))
            {
                cantidadesViejas.TryGetValue(varianteId, out var viejo);
                cantidadesNuevas.TryGetValue(varianteId, out var nuevo);
                var delta = nuevo - viejo;
                if (delta != 0) deltas.Add((varianteId, delta));
            }
            if (deltas.Count == 0) return;

            // Validar agregado antes de tocar filas
            var faltantes = new List<string>();
            foreach (var (varianteId, delta) in deltas.Where(d => d.delta > 0))
            {
                var filas = await ObtenerExistenciasVarianteAsync(context, varianteId);
                var disponible = filas.Sum(f => f.CantidadDisponible);
                if (disponible < delta)
                    faltantes.Add($"variante {varianteId}: disponible {disponible}, requerido {delta}");
            }
            if (faltantes.Count > 0)
                throw new InvalidOperationException(
                    "Stock insuficiente para editar la orden: " + string.Join("; ", faltantes));

            foreach (var (varianteId, delta) in deltas)
            {
                var filas = await ObtenerExistenciasVarianteAsync(context, varianteId);
                if (filas.Count == 0) continue;

                if (delta > 0)
                {
                    // Consumo distribuido: primero la sede con más stock
                    var ordenadas = filas.OrderByDescending(f => f.CantidadDisponible).ThenBy(f => f.Id).ToList();
                    var restante = delta;
                    foreach (var fila in ordenadas)
                    {
                        if (restante <= 0) break;
                        var tomar = Math.Min(fila.CantidadDisponible, restante);
                        if (tomar <= 0) continue;

                        context.MovimientosInventario.Add(new MovimientoInventario
                        {
                            ExistenciaId    = fila.Id,
                            Cantidad        = tomar,
                            TipoMovimiento  = "salida",
                            TipoReferencia  = "edicion_orden",
                            Observaciones   = $"Edición {orden.Numero}",
                            UsuarioId       = orden.UsuarioId,
                            FechaMovimiento = DateTime.Now
                        });
                        fila.CantidadDisponible -= tomar;
                        fila.FechaActualizacion  = DateTime.Now;
                        restante -= tomar;
                    }
                }
                else
                {
                    // Devolución: primera fila
                    var fila = filas.OrderBy(f => f.Id).First();
                    context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ExistenciaId    = fila.Id,
                        Cantidad        = Math.Abs(delta),
                        TipoMovimiento  = "entrada",
                        TipoReferencia  = "edicion_orden",
                        Observaciones   = $"Edición {orden.Numero}",
                        UsuarioId       = orden.UsuarioId,
                        FechaMovimiento = DateTime.Now
                    });
                    fila.CantidadDisponible += Math.Abs(delta);
                    fila.FechaActualizacion  = DateTime.Now;
                }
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
            var montosPagados = await context.PagosOrden
                .Where(p => p.OrdenTrabajoId == ordenId)
                .Select(p => p.Monto)
                .ToListAsync();
            var yaPagado = montosPagados.Sum();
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
            var montosPagados = await context.PagosOrden
                .Where(p => p.OrdenTrabajoId == ordenId)
                .Select(p => p.Monto)
                .ToListAsync();
            var pagado = montosPagados.Sum();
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
