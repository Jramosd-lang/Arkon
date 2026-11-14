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

        /// <summary>
        /// Listado de ventas/encargos (excluye cotizaciones) SIN items.
        /// Para tablas y dashboards: evita materializar todos los items históricos.
        /// </summary>
        public async Task<List<OrdenTrabajo>> ObtenerVentasAsync(bool incluirCancelados = false)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Where(o => o.TipoOrden != TipoOrden.Cotizacion
                         && (incluirCancelados || o.Estado != EstadoOrden.Cancelado))
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<(List<OrdenTrabajo> Items, int Total)> ObtenerVentasPaginaAsync(
            bool incluirCancelados, string? estado, int pagina, int tamanoPagina, string? terminoCliente = null)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);
            await using var context = await _contextFactory.CreateDbContextAsync();

            var query = context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Where(o => o.TipoOrden != TipoOrden.Cotizacion
                         && (incluirCancelados || o.Estado != EstadoOrden.Cancelado));
            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(o => o.Estado == estado);
            query = AplicarFiltroCliente(query, terminoCliente);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(o => o.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();
            return (items, total);
        }

        public async Task<List<OrdenTrabajo>> ObtenerVentasPorEstadosAsync(IEnumerable<string> estados, int cantidad)
        {
            var estadosLista = estados.Distinct().ToList();
            if (estadosLista.Count == 0 || cantidad <= 0) return new List<OrdenTrabajo>();
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Where(o => o.TipoOrden != TipoOrden.Cotizacion && estadosLista.Contains(o.Estado))
                .OrderByDescending(o => o.FechaCreacion)
                .Take(cantidad)
                .ToListAsync();
        }

        /// <summary>Listado de cotizaciones SIN items (filtro en SQL, no en memoria).</summary>
        public async Task<List<OrdenTrabajo>> ObtenerCotizacionesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.Usuario)
                .Where(o => o.TipoOrden == TipoOrden.Cotizacion)
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<(List<OrdenTrabajo> Items, int Total)> ObtenerCotizacionesPaginaAsync(
            int pagina, int tamanoPagina, string? terminoCliente = null)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);
            await using var context = await _contextFactory.CreateDbContextAsync();
            var query = context.OrdenesTrabajo.AsNoTracking()
                .Include(o => o.Cliente).Include(o => o.Usuario)
                .Where(o => o.TipoOrden == TipoOrden.Cotizacion);
            query = AplicarFiltroCliente(query, terminoCliente);
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(o => o.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToListAsync();
            return (items, total);
        }

        /// <summary>
        /// Filtra en la base de datos por los datos operativos de un cliente. Se mantienen
        /// las órdenes de consumidor final fuera del resultado cuando se está buscando.
        /// </summary>
        private static IQueryable<OrdenTrabajo> AplicarFiltroCliente(
            IQueryable<OrdenTrabajo> query, string? terminoCliente)
        {
            if (string.IsNullOrWhiteSpace(terminoCliente)) return query;

            var patron = $"%{terminoCliente.Trim()}%";
            return query.Where(o => o.Cliente != null &&
                (EF.Functions.Like(o.Cliente.PrimerNombre, patron)
                 || EF.Functions.Like(o.Cliente.SegundoNombre ?? "", patron)
                 || EF.Functions.Like(o.Cliente.PrimerApellido, patron)
                 || EF.Functions.Like(o.Cliente.SegundoApellido ?? "", patron)
                 || EF.Functions.Like(o.Cliente.NombreComercial ?? "", patron)
                 || EF.Functions.Like(o.Cliente.Telefono, patron)));
        }

        /// <summary>Búsqueda de órdenes por número directamente en SQL (para BuscadorGlobal).</summary>
        public async Task<List<OrdenTrabajo>> BuscarPorNumeroAsync(string termino, int take = 5)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Where(o => o.Numero.Contains(termino))
                .OrderByDescending(o => o.FechaCreacion)
                .Take(take)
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

        /// <summary>
        /// Órdenes que recibieron al menos un pago en la fecha indicada. Es la base
        /// correcta para conciliar el cierre de caja: incluye encargos creados otros
        /// días y cobrados hoy, y no depende de la fecha de creación de la orden.
        /// </summary>
        public async Task<List<OrdenTrabajo>> ObtenerConPagosEnFechaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var desde = fecha.Date;
            var hasta = desde.AddDays(1);

            var ids = await context.PagosOrden
                .AsNoTracking()
                .Where(p => p.Fecha >= desde && p.Fecha < hasta)
                .Select(p => p.OrdenTrabajoId)
                .Distinct()
                .ToListAsync();
            if (ids.Count == 0) return new List<OrdenTrabajo>();

            return await context.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Cliente)
                .Include(o => o.ItemsOrdenTrabajo)
                .Where(o => ids.Contains(o.Id))
                .OrderByDescending(o => o.FechaCreacion)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo> CrearAsync(OrdenTrabajo orden)
        {
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            if (!string.IsNullOrWhiteSpace(orden.ClaveOperacion))
            {
                var existente = await context.OrdenesTrabajo
                    .Include(o => o.ItemsOrdenTrabajo)
                    .FirstOrDefaultAsync(o => o.ClaveOperacion == orden.ClaveOperacion);
                if (existente is not null) return existente;
            }
            await using var tx = await context.Database.BeginTransactionAsync();
            if (orden.TipoOrden != TipoOrden.Cotizacion)
                await ValidarStockAsync(context, orden);

            Cliente? cliente = null;
            if (orden.ClienteId.HasValue)
            {
                cliente = await context.Clientes.FirstOrDefaultAsync(c => c.Id == orden.ClienteId.Value)
                    ?? throw new InvalidOperationException("El cliente seleccionado no existe.");
                if (cliente.Estado != Estado.Activo || cliente.BloqueadoComercial)
                    throw new InvalidOperationException("El cliente está inactivo o restringido y no puede usarse en nuevos pedidos.");
            }

            orden.FechaCreacion = DateTime.Now;
            if (cliente is not null) cliente.FechaUltimaOperacion = orden.FechaCreacion;
            orden.Numero = await GenerarNumeroOrdenAsync(context);
            context.OrdenesTrabajo.Add(orden);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException) when (!string.IsNullOrWhiteSpace(orden.ClaveOperacion))
            {
                // Otra solicitud igual ganó la carrera; no se descuenta stock dos veces.
                var existente = await context.OrdenesTrabajo
                    .Include(o => o.ItemsOrdenTrabajo)
                    .FirstOrDefaultAsync(o => o.ClaveOperacion == orden.ClaveOperacion);
                if (existente is not null) return existente;
                throw;
            }

            if (orden.TipoOrden != TipoOrden.Cotizacion)
            {
                // La orden, sus ítems y el descuento pertenecen a la misma transacción.
                context.LogEventos.Add(new LogEvento
                {
                    FechaHora = DateTime.Now,
                    Categoria = "Ventas",
                    Mensaje = "Orden creada y stock descontado",
                    Detalle = $"Orden #{orden.Id}: {orden.TotalMonto ?? 0:N0}",
                    UsuarioId = orden.UsuarioId
                });
                await DescontarStockAsync(context, orden);
            }

            await tx.CommitAsync();

            return orden;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        // Cache compartido por operación: evita resolver la misma variante N veces
        private static async Task<VarianteProducto?> ResolverVarianteAsync(
            SistemaGestionContext context, ItemOrdenTrabajo item,
            Dictionary<(int ProductoId, int? VarianteId), VarianteProducto?>? cache = null)
        {
            if (item.ProductoId is null) return null;

            var key = (item.ProductoId.Value, item.VarianteProductoId);
            if (cache is not null && cache.TryGetValue(key, out var cached)) return cached;

            VarianteProducto? resultado;
            if (item.VarianteProductoId.HasValue)
            {
                var porId = await context.VariantesProductos
                    .FirstOrDefaultAsync(v => v.Id == item.VarianteProductoId.Value);
                resultado = porId;
            }
            else
            {
                resultado = await context.VariantesProductos
                    .Where(v => v.ProductoId == item.ProductoId.Value && v.Estado == Estado.Activo)
                    .FirstOrDefaultAsync();
            }

            if (cache is not null) cache[key] = resultado;
            return resultado;
        }

        // Carga TODAS las existencias de las variantes involucradas en un solo query
        private static async Task<List<ExistenciaInventario>> ObtenerExistenciasLoteAsync(
            SistemaGestionContext context, IReadOnlyCollection<int> varianteIds)
        {
            if (varianteIds.Count == 0) return new List<ExistenciaInventario>();
            return await context.ExistenciasInventario
                .Where(e => varianteIds.Contains(e.VarianteId))
                .ToListAsync();
        }

        /// <summary>
        /// Ids de los productos que REALMENTE controlan stock (requiere_inventario = true).
        /// Los productos sin control de inventario se venden libremente sin tocar stock.
        /// </summary>
        private static async Task<HashSet<int>> ObtenerProductosConInventarioAsync(
            SistemaGestionContext context, IEnumerable<ItemOrdenTrabajo> items)
        {
            var ids = items.Where(i => i.ProductoId.HasValue)
                           .Select(i => i.ProductoId!.Value)
                           .Distinct()
                           .ToList();
            if (ids.Count == 0) return new HashSet<int>();
            var conInventario = await context.Productos
                .Where(p => ids.Contains(p.Id) && p.RequiereInventario)
                .Select(p => p.Id)
                .ToListAsync();
            return conInventario.ToHashSet();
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
            var cache = new Dictionary<(int, int?), VarianteProducto?>();
            var itemsConVariante = new List<(ItemOrdenTrabajo Item, VarianteProducto Variante)>();
            var insuficientes = new List<string>();

            // Solo los productos con requiere_inventario controlan stock
            var conInventario = await ObtenerProductosConInventarioAsync(context, orden.ItemsOrdenTrabajo);

            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null || item.EsServicio || !conInventario.Contains(item.ProductoId.Value))
                    continue; // sin control de inventario: se vende libremente

                var variante = await ResolverVarianteAsync(context, item, cache);
                if (variante is null)
                {
                    // Producto con inventario pero sin variante registrada: no hay stock que descontar
                    insuficientes.Add(
                        $"{item.Descripcion}: sin registro de inventario (disponible 0), solicitado {item.Cantidad}");
                    continue;
                }
                itemsConVariante.Add((item, variante));
            }

            if (itemsConVariante.Count == 0)
            {
                if (insuficientes.Count > 0)
                    throw new InvalidOperationException(
                        "Stock insuficiente para: " + string.Join("; ", insuficientes));
                return;
            }

            // Un solo query para todas las variantes. Una variante SIN filas de
            // existencia cuenta como stock 0 (no se puede vender sin registro).
            var ids = itemsConVariante.Select(x => x.Variante.Id).Distinct().ToList();
            var filas = await ObtenerExistenciasLoteAsync(context, ids);
            var disponiblePorVariante = filas
                .GroupBy(f => f.VarianteId)
                .ToDictionary(g => g.Key, g => g.Sum(f => f.CantidadDisponible));

            foreach (var grupo in itemsConVariante.GroupBy(x => x.Variante.Id))
            {
                var disponible = disponiblePorVariante.TryGetValue(grupo.Key, out var d) ? d : 0;
                var solicitado = grupo.Sum(x => x.Item.Cantidad);

                if (disponible < solicitado)
                    insuficientes.Add(
                        $"{grupo.First().Item.Descripcion}: disponible {disponible}, solicitado {solicitado}");
            }

            if (insuficientes.Count > 0)
                throw new InvalidOperationException(
                    "Stock insuficiente para: " + string.Join("; ", insuficientes));
        }

        private static async Task DescontarStockAsync(SistemaGestionContext context, OrdenTrabajo orden)
        {
            var cache = new Dictionary<(int, int?), VarianteProducto?>();
            var itemsConVariante = new List<(ItemOrdenTrabajo Item, VarianteProducto Variante)>();

            // Solo productos con requiere_inventario descuentan stock
            var conInventario = await ObtenerProductosConInventarioAsync(context, orden.ItemsOrdenTrabajo);

            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null || item.EsServicio || !conInventario.Contains(item.ProductoId.Value))
                    continue; // venta libre: no toca inventario
                var variante = await ResolverVarianteAsync(context, item, cache);
                if (variante is not null) itemsConVariante.Add((item, variante));
            }

            if (itemsConVariante.Count == 0)
            {
                await context.SaveChangesAsync();
                return;
            }

            // Un solo query para todas las variantes
            var ids = itemsConVariante.Select(x => x.Variante.Id).Distinct().ToList();
            var filasPorVariante = (await ObtenerExistenciasLoteAsync(context, ids))
                .GroupBy(f => f.VarianteId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var (item, variante) in itemsConVariante)
            {
                if (!filasPorVariante.TryGetValue(variante.Id, out var filas) || filas.Count == 0) continue;

                var ordenadas = filas
                    .OrderByDescending(f => f.CantidadDisponible)
                    .ThenBy(f => f.Id)
                    .ToList();

                // Distribuye el consumo entre sedes: primero la que más stock tiene
                var restante = item.Cantidad;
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
            var cache = new Dictionary<(int, int?), VarianteProducto?>();
            var itemsConVariante = new List<(ItemOrdenTrabajo Item, VarianteProducto Variante)>();

            // Solo se restaura stock de productos que lo controlan
            var conInventario = await ObtenerProductosConInventarioAsync(context, orden.ItemsOrdenTrabajo);

            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null || item.EsServicio || !conInventario.Contains(item.ProductoId.Value))
                    continue;
                var variante = await ResolverVarianteAsync(context, item, cache);
                if (variante is not null) itemsConVariante.Add((item, variante));
            }

            if (itemsConVariante.Count == 0) return;

            var ids = itemsConVariante.Select(x => x.Variante.Id).Distinct().ToList();
            var filasPorVariante = (await ObtenerExistenciasLoteAsync(context, ids))
                .GroupBy(f => f.VarianteId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var (item, variante) in itemsConVariante)
            {
                if (!filasPorVariante.TryGetValue(variante.Id, out var filas) || filas.Count == 0) continue;

                var fila = filas.OrderBy(f => f.Id).First();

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
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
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

            var estadoActual = await context.OrdenesTrabajo
                .Where(o => o.Id == orden.Id)
                .Select(o => o.Estado)
                .FirstOrDefaultAsync();
            if (estadoActual is null)
                throw new InvalidOperationException("La orden no existe.");
            if (estadoActual is EstadoOrden.Cancelado or EstadoOrden.Entregado
                or EstadoOrden.Completado or EstadoOrden.Convertida or EstadoOrden.Expirada)
                throw new InvalidOperationException("No se puede editar una orden cerrada, entregada, cancelada o expirada.");

            // Ensure new items have no stale IDs
            foreach (var item in orden.ItemsOrdenTrabajo)
                item.Id = 0;

            await using var tx = await context.Database.BeginTransactionAsync();

            // Reemplazo real de ítems: los viejos se eliminan y los nuevos se insertan
            // en la misma transacción. Sin esto, EF solo agrega los nuevos y duplica
            // las líneas de la orden (afectando totales y la devolución de stock).
            context.ItemsOrdenTrabajo.RemoveRange(itemsViejos);

            // Ajuste de stock por delta (solo órdenes que descontaron stock al crearse):
            // la edición debe compensar la diferencia entre ítems viejos y nuevos.
            if (orden.TipoOrden != TipoOrden.Cotizacion && orden.TipoOrden != null)
                await AjustarStockEdicionAsync(context, orden, itemsViejos);

            var anterior = await context.OrdenesTrabajo.AsNoTracking()
                .Where(o => o.Id == orden.Id)
                .Select(o => o.DescuentoMonto)
                .FirstOrDefaultAsync();
            context.OrdenesTrabajo.Update(orden);
            if (anterior != orden.DescuentoMonto)
            {
                context.LogEventos.Add(new LogEvento
                {
                    FechaHora = DateTime.Now,
                    Categoria = "Ventas",
                    Mensaje = "Descuento de orden actualizado",
                    Detalle = $"Orden #{orden.Id}: {(anterior ?? 0):N0} → {(orden.DescuentoMonto ?? 0):N0}",
                    UsuarioId = orden.UsuarioId
                });
            }
            await context.SaveChangesAsync();
            await tx.CommitAsync();
            return orden;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        private static async Task AjustarStockEdicionAsync(
            SistemaGestionContext context, OrdenTrabajo orden, List<ItemOrdenTrabajo> itemsViejos)
        {
            // Delta agregado POR VARIANTE (no por fila): consistente con lo que
            // muestra el UI multi-sede. Un solo cache de variantes y un solo
            // query de existencias para toda la operación.
            // Solo cuentan los productos con requiere_inventario.
            var cache = new Dictionary<(int, int?), VarianteProducto?>();
            var conInventario = await ObtenerProductosConInventarioAsync(
                context, itemsViejos.Concat(orden.ItemsOrdenTrabajo));

            var cantidadesViejas = new Dictionary<int, int>();
            foreach (var item in itemsViejos)
            {
                if (item.ProductoId is null || item.EsServicio || !conInventario.Contains(item.ProductoId.Value)) continue;
                var variante = await ResolverVarianteAsync(context, item, cache);
                if (variante is null) continue;
                cantidadesViejas.TryGetValue(variante.Id, out var qty);
                cantidadesViejas[variante.Id] = qty + item.Cantidad;
            }

            var cantidadesNuevas = new Dictionary<int, int>();
            foreach (var item in orden.ItemsOrdenTrabajo)
            {
                if (item.ProductoId is null || item.EsServicio || !conInventario.Contains(item.ProductoId.Value)) continue;
                var variante = await ResolverVarianteAsync(context, item, cache);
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

            // Un solo query para todas las variantes afectadas
            var ids = deltas.Select(d => d.varianteId).Distinct().ToList();
            var filasPorVariante = (await ObtenerExistenciasLoteAsync(context, ids))
                .GroupBy(f => f.VarianteId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // Validar agregado antes de tocar filas. Variante sin filas = disponible 0.
            var faltantes = new List<string>();
            foreach (var (varianteId, delta) in deltas.Where(d => d.delta > 0))
            {
                var disponible = filasPorVariante.TryGetValue(varianteId, out var filasVal)
                    ? filasVal.Sum(f => f.CantidadDisponible)
                    : 0;
                if (disponible < delta)
                    faltantes.Add($"variante {varianteId}: disponible {disponible}, requerido {delta}");
            }
            if (faltantes.Count > 0)
                throw new InvalidOperationException(
                    "Stock insuficiente para editar la orden: " + string.Join("; ", faltantes));

            foreach (var (varianteId, delta) in deltas)
            {
                if (!filasPorVariante.TryGetValue(varianteId, out var filas) || filas.Count == 0) continue;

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

        public async Task CambiarEstadoAsync(int id, string nuevoEstado)
        {
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesTrabajo
                .Include(o => o.ItemsOrdenTrabajo)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (orden is null) return;

            FlujoEstadoOrden.ValidarCambio(orden.Estado, nuevoEstado);
            if (orden.Estado == nuevoEstado) return;

            var estadoAnterior = orden.Estado;
            orden.Estado = nuevoEstado;
            if (nuevoEstado == EstadoOrden.Entregado)
                orden.FechaEntrega = DateTime.Now;

            // Cancelar una orden que descontó stock debe devolverlo (transacción:
            // estado y movimientos se aplican juntos o no se aplican)
            await using var tx = await context.Database.BeginTransactionAsync();
            if (nuevoEstado == EstadoOrden.Cancelado
                && estadoAnterior != EstadoOrden.Cancelado
                && orden.TipoOrden != TipoOrden.Cotizacion)
                await RestaurarStockAsync(context, orden);

            context.LogEventos.Add(new LogEvento
            {
                FechaHora = DateTime.Now,
                Categoria = "Ventas",
                Mensaje = "Estado de orden actualizado",
                Detalle = $"Orden #{orden.Id}: {estadoAnterior} → {nuevoEstado}",
                UsuarioId = orden.UsuarioId
            });

            await context.SaveChangesAsync();
            await tx.CommitAsync();
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
        }

        public async Task EliminarAsync(int id)
        {
            await CambiarEstadoAsync(id, EstadoOrden.Cancelado);
        }

        public async Task<PagoOrden> RegistrarPagoAsync(int ordenId, decimal monto, string metodoPago, int usuarioId, string? observaciones = null)
        {
            await BloqueoOperacionesCriticas.Instancia.WaitAsync();
            try
            {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var orden = await context.OrdenesTrabajo.FindAsync(ordenId)
                ?? throw new InvalidOperationException("La orden no existe.");
            if (orden.TipoOrden == TipoOrden.Cotizacion)
                throw new InvalidOperationException("Una cotización no registra pagos.");
            if (orden.Estado == EstadoOrden.Cancelado)
                throw new InvalidOperationException("No se pueden registrar pagos para una orden cancelada.");
            if (monto <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero.");

            var total = orden.TotalMonto ?? 0m;
            var yaPagado = Moneda.DesdeDouble(await context.PagosOrden
                .Where(p => p.OrdenTrabajoId == ordenId)
                .SumAsync(p => (double?)p.Monto) ?? 0d);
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
            context.LogEventos.Add(new LogEvento
            {
                FechaHora = pago.Fecha,
                Categoria = "Caja",
                Mensaje = "Pago registrado",
                Detalle = $"Orden #{ordenId}: {monto:N0} · {metodoPago}",
                UsuarioId = usuarioId
            });
            await context.SaveChangesAsync();
            return pago;
            }
            finally
            {
                BloqueoOperacionesCriticas.Instancia.Release();
            }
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
            var pagado = Moneda.DesdeDouble(await context.PagosOrden
                .Where(p => p.OrdenTrabajoId == ordenId)
                .SumAsync(p => (double?)p.Monto) ?? 0d);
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
