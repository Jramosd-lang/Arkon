using AccesoDatos.Contexto;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class DashboardService : IDashboardService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        private static readonly string[] EstadosVendidos = new[] { EstadoOrden.Entregado, EstadoOrden.Completado };
        private static readonly string[] TiposVenta      = new[] { TipoOrden.Venta, TipoOrden.Encargo };

        public DashboardService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<ResumenDashboard> ObtenerResumenAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var hoy = DateTime.Now.Date;
            var manana = hoy.AddDays(1);
            var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
            var inicioMesAnt = inicioMes.AddMonths(-1);

            // Agregaciones en SQL (Sum/Count escalares) en lugar de materializar montos.
            // SQLite no suma decimal: se suma double y se convierte con Moneda.DesdeDouble.
            var ingresosHoy = Moneda.DesdeDouble(await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= hoy
                         && o.FechaCreacion < manana
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .SumAsync(o => (double?)o.TotalMonto) ?? 0d);
            var ordenesHoy = await context.OrdenesTrabajo
                .CountAsync(o => o.FechaCreacion >= hoy
                          && o.FechaCreacion < manana
                          && TiposVenta.Contains(o.TipoOrden)
                          && EstadosVendidos.Contains(o.Estado));

            var ingresosMes = Moneda.DesdeDouble(await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicioMes
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .SumAsync(o => (double?)o.TotalMonto) ?? 0d);
            var ordenesMes = await context.OrdenesTrabajo
                .CountAsync(o => o.FechaCreacion >= inicioMes
                          && TiposVenta.Contains(o.TipoOrden)
                          && EstadosVendidos.Contains(o.Estado));
            var ticketMes   = ordenesMes > 0 ? ingresosMes / ordenesMes : 0m;

            var ingresosMesAnt = Moneda.DesdeDouble(await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicioMesAnt
                         && o.FechaCreacion <  inicioMes
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .SumAsync(o => (double?)o.TotalMonto) ?? 0d);

            var clientesActivos = await context.Clientes
                .CountAsync(c => c.Estado == Estado.Activo);

            var productosActivos = await context.Productos
                .CountAsync(p => p.Estado == Estado.Activo && p.FechaEliminacion == null);

            var productosBajoStock = await context.ExistenciasInventario
                .CountAsync(e => e.StockMinimo.HasValue
                              && e.CantidadDisponible <= e.StockMinimo.Value);

            var ordenesPendientes = await context.OrdenesTrabajo
                .CountAsync(o => o.Estado == EstadoOrden.Pendiente && TiposVenta.Contains(o.TipoOrden));

            var ordenesEnProceso = await context.OrdenesTrabajo
                .CountAsync(o => o.Estado == EstadoOrden.EnProceso && TiposVenta.Contains(o.TipoOrden));

            var ordenesCompletadas = await context.OrdenesTrabajo
                .CountAsync(o => EstadosVendidos.Contains(o.Estado) && TiposVenta.Contains(o.TipoOrden));

            return new ResumenDashboard
            {
                IngresosHoy         = ingresosHoy,
                IngresosMes         = ingresosMes,
                IngresosMesAnterior = ingresosMesAnt,
                TicketPromedioMes   = ticketMes,
                OrdenesHoy          = ordenesHoy,
                OrdenesMes          = ordenesMes,
                ClientesActivos     = clientesActivos,
                ProductosActivos    = productosActivos,
                ProductosBajoStock  = productosBajoStock,
                OrdenenesPendientes = ordenesPendientes,
                OrdenesEnProceso    = ordenesEnProceso,
                OrdenesCompletadas  = ordenesCompletadas
            };
        }

        public async Task<GraficasDashboard> ObtenerGraficasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var ingresos30 = await ObtenerIngresosUltimosDiasAsync(context, 30);
            var ingresos12m = await ObtenerIngresosUltimosMesesAsync(context, 12);
            var topProds = await ObtenerTopProductosAsync(context, 5, null);

            var inicioMes = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

            var ordenesMes = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicioMes
                         && TiposVenta.Contains(o.TipoOrden)
                         && o.Estado != EstadoOrden.Cancelado)
                .Select(o => new { o.TipoOrden, o.Prioridad })
                .ToListAsync();

            var porTipo = ordenesMes
                .GroupBy(o => o.TipoOrden)
                .Select(g => new PuntoSerie { Etiqueta = g.Key, Valor = g.Count() })
                .ToList();

            var porPrioridad = ordenesMes
                .GroupBy(o => string.IsNullOrWhiteSpace(o.Prioridad) ? "normal" : o.Prioridad)
                .Select(g => new PuntoSerie { Etiqueta = g.Key, Valor = g.Count() })
                .ToList();

            return new GraficasDashboard
            {
                IngresosUltimos30Dias = ingresos30,
                IngresosUltimos12Meses = ingresos12m,
                TopProductos = topProds,
                OrdenesPorTipo = porTipo,
                OrdenesPorPrioridad = porPrioridad
            };
        }

        public async Task<List<PuntoSerie>> ObtenerIngresosUltimosDiasAsync(int dias = 30)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await ObtenerIngresosUltimosDiasAsync(context, dias);
        }

        private static async Task<List<PuntoSerie>> ObtenerIngresosUltimosDiasAsync(SistemaGestionContext context, int dias)
        {
            var hoy = DateTime.Now.Date;
            var desde = hoy.AddDays(-(dias - 1));

            // Agrupación en SQL: solo llega una fila por día, no todas las órdenes
            var agrupado = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= desde
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .GroupBy(o => o.FechaCreacion.Date)
                .Select(g => new { Dia = g.Key, Total = g.Sum(x => (double?)x.TotalMonto) ?? 0d })
                .ToListAsync();
            var dict = agrupado.ToDictionary(x => x.Dia, x => x.Total);

            var serie = new List<PuntoSerie>();
            for (int i = 0; i < dias; i++)
            {
                var dia = desde.AddDays(i);
                serie.Add(new PuntoSerie
                {
                    Etiqueta = dia.ToString("dd/MM"),
                    Valor = dict.TryGetValue(dia, out var v) ? Moneda.DesdeDouble(v) : 0m
                });
            }
            return serie;
        }

        public async Task<List<PuntoSerie>> ObtenerIngresosUltimosMesesAsync(int meses = 12)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await ObtenerIngresosUltimosMesesAsync(context, meses);
        }

        private static async Task<List<PuntoSerie>> ObtenerIngresosUltimosMesesAsync(SistemaGestionContext context, int meses)
        {
            var hoy = DateTime.Now.Date;
            var inicio = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-(meses - 1));

            // Agrupación en SQL por año/mes
            var agrupado = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicio
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .GroupBy(o => new { o.FechaCreacion.Year, o.FechaCreacion.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => (double?)x.TotalMonto) ?? 0d })
                .ToListAsync();
            var dict = agrupado.ToDictionary(x => (x.Year, x.Month), x => x.Total);

            var serie = new List<PuntoSerie>();
            for (int i = 0; i < meses; i++)
            {
                var m = inicio.AddMonths(i);
                serie.Add(new PuntoSerie
                {
                    Etiqueta = m.ToString("MMM yy"),
                    Valor = dict.TryGetValue((m.Year, m.Month), out var v) ? Moneda.DesdeDouble(v) : 0m
                });
            }
            return serie;
        }

        public async Task<List<VentaProducto>> ObtenerTopProductosAsync(int top = 10, DateTime? desde = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await ObtenerTopProductosAsync(context, top, desde);
        }

        private static async Task<List<VentaProducto>> ObtenerTopProductosAsync(SistemaGestionContext context, int top, DateTime? desde)
        {
            var items = await ObtenerVentasPorProductoAsync(context, desde, null);
            return items.OrderByDescending(x => x.IngresoTotal).Take(top).ToList();
        }

        public async Task<List<VentaProducto>> ObtenerVentasPorProductoAsync(DateTime? desde = null, DateTime? hasta = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await ObtenerVentasPorProductoAsync(context, desde, hasta);
        }

        private static async Task<List<VentaProducto>> ObtenerVentasPorProductoAsync(SistemaGestionContext context, DateTime? desde, DateTime? hasta)
        {
            // GroupBy completo en SQL: solo llegan agregados, no el histórico de items
            var query = context.ItemsOrdenTrabajo
                .Where(i => TiposVenta.Contains(i.OrdenTrabajo.TipoOrden)
                         && EstadosVendidos.Contains(i.OrdenTrabajo.Estado));

            if (desde.HasValue)
                query = query.Where(i => i.OrdenTrabajo.FechaCreacion >= desde.Value);
            if (hasta.HasValue)
                query = query.Where(i => i.OrdenTrabajo.FechaCreacion < hasta.Value);

            var data = await query
                .GroupBy(i => new
                {
                    i.ProductoId,
                    i.VarianteProductoId,
                    Talla = i.Talla ?? "",
                    Color = i.Color ?? "",
                    i.Descripcion
                })
                .Select(g => new
                {
                    g.Key,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Ingreso  = g.Sum(x => (double?)x.SubtotalMonto ?? (double?)x.PrecioUnitario * x.Cantidad) ?? 0d,
                    Ordenes  = g.Select(x => x.OrdenTrabajoId).Distinct().Count()
                })
                .ToListAsync();

            return data
                .Select(x =>
                {
                    var nombre = string.IsNullOrWhiteSpace(x.Key.Descripcion) ? "(sin nombre)" : x.Key.Descripcion.Trim();
                    // Si la descripción no trae ya el detalle de variante, anéxalo
                    if (!nombre.Contains('(') && (x.Key.Talla.Length > 0 || x.Key.Color.Length > 0))
                    {
                        var parts = new List<string>();
                        if (x.Key.Talla.Length > 0) parts.Add($"Talla {x.Key.Talla}");
                        if (x.Key.Color.Length > 0) parts.Add(x.Key.Color);
                        nombre += $" ({string.Join(" · ", parts)})";
                    }
                    return new VentaProducto
                    {
                        Producto = nombre,
                        CantidadVendida = x.Cantidad,
                        IngresoTotal = Moneda.DesdeDouble(x.Ingreso),
                        NumeroOrdenes = x.Ordenes
                    };
                })
                .OrderByDescending(x => x.IngresoTotal)
                .ToList();
        }

        public async Task<List<VentaProducto>> ObtenerProductosConVentasAsync(DateTime? desde = null)
        {
            var items = await ObtenerVentasPorProductoAsync(desde, null);
            return items.OrderByDescending(x => x.IngresoTotal).ToList();
        }

        public async Task<List<TopCliente>> ObtenerTopClientesAsync(int top = 10, DateTime? desde = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var query = context.OrdenesTrabajo
                .Where(o => TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado)
                         && o.ClienteId.HasValue
                         && o.TotalMonto.HasValue);

            if (desde.HasValue)
                query = query.Where(o => o.FechaCreacion >= desde.Value);

            // GroupBy en SQL: solo llegan agregados por cliente
            var datos = await query
                .GroupBy(o => new
                {
                    ClienteId = o.ClienteId!.Value,
                    Nombre = o.Cliente!.PrimerNombre + " " + o.Cliente.PrimerApellido
                })
                .Select(g => new
                {
                    g.Key.ClienteId,
                    Nombre = g.Key.Nombre,
                    NumeroOrdenes = g.Count(),
                    IngresoTotal = g.Sum(x => (double?)x.TotalMonto) ?? 0d
                })
                .ToListAsync();

            return datos
                .Select(x => new TopCliente
                {
                    Nombre        = x.Nombre.Trim(),
                    NumeroOrdenes = x.NumeroOrdenes,
                    IngresoTotal  = Moneda.DesdeDouble(x.IngresoTotal),
                    TicketPromedio = x.NumeroOrdenes > 0 ? Moneda.DesdeDouble(x.IngresoTotal) / x.NumeroOrdenes : 0m
                })
                .OrderByDescending(c => c.IngresoTotal)
                .Take(top)
                .ToList();
        }

        public async Task<List<PuntoSerieProducto>> ObtenerSerieTemporalProductoAsync(
            int? productoId, int? varianteId, int dias = 30)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var hoy   = DateTime.Now.Date;
            var desde = hoy.AddDays(-(dias - 1));

            var query = context.ItemsOrdenTrabajo
                .Where(i => i.OrdenTrabajo.FechaCreacion >= desde
                         && TiposVenta.Contains(i.OrdenTrabajo.TipoOrden)
                         && EstadosVendidos.Contains(i.OrdenTrabajo.Estado));

            if (productoId.HasValue)
                query = query.Where(i => i.ProductoId == productoId.Value);
            if (varianteId.HasValue)
                query = query.Where(i => i.VarianteProductoId == varianteId.Value);

            // Agrupación diaria en SQL
            var agrupado = await query
                .GroupBy(i => i.OrdenTrabajo.FechaCreacion.Date)
                .Select(g => new {
                    Dia = g.Key,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Ingreso  = g.Sum(x => (double?)x.SubtotalMonto ?? (double?)x.PrecioUnitario * x.Cantidad) ?? 0d
                })
                .ToListAsync();
            var dict = agrupado.ToDictionary(x => x.Dia, x => (x.Cantidad, x.Ingreso));

            return Enumerable.Range(0, dias)
                .Select(i =>
                {
                    var dia = desde.AddDays(i);
                    dict.TryGetValue(dia, out var v);
                    return new PuntoSerieProducto
                    {
                        Etiqueta = dia.ToString("dd/MM"),
                        Cantidad = v.Cantidad,
                        Ingreso  = Moneda.DesdeDouble(v.Ingreso)
                    };
                })
                .ToList();
        }

        /// <summary>
        /// Margen de ganancia por rango: para productos con inventario es
        /// precio − costo estimado; los cargos de servicio (bordados extra) son
        /// ganancia neta y se atribuyen al producto decorado (ProductoId).
        /// Granularidad: dia | semana | mes | año.
        /// </summary>
        public async Task<MargenReporte> ObtenerMargenAsync(DateTime desde, DateTime hasta, string granularidad = "mes")
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            // SQLite no hace aritmética decimal: se proyecta a double y se redondea en el cliente
            var datos = await context.ItemsOrdenTrabajo
                .Where(i => TiposVenta.Contains(i.OrdenTrabajo.TipoOrden)
                         && EstadosVendidos.Contains(i.OrdenTrabajo.Estado)
                         && i.OrdenTrabajo.FechaCreacion >= desde
                         && i.OrdenTrabajo.FechaCreacion < hasta)
                .Select(i => new
                {
                    Fecha = i.OrdenTrabajo.FechaCreacion,
                    i.Cantidad,
                    i.EsServicio,
                    i.ProductoId,
                    Precio = (double?)i.SubtotalMonto ?? (double?)i.PrecioUnitario * i.Cantidad
                })
                .ToListAsync();

            // Nombres y costos de los productos involucrados (un solo query)
            var productosIds = datos.Where(d => d.ProductoId.HasValue).Select(d => d.ProductoId!.Value).Distinct().ToList();
            var productos = await context.Productos
                .AsNoTracking()
                .Where(p => productosIds.Contains(p.Id))
                .Select(p => new { p.Id, p.Nombre, p.CostoEstimado })
                .ToDictionaryAsync(p => p.Id);

            string NombreDe(int? productoId)
                => productoId.HasValue && productos.TryGetValue(productoId.Value, out var p) ? p.Nombre : "(sin producto)";
            double CostoDe(int? productoId)
                => productoId.HasValue && productos.TryGetValue(productoId.Value, out var p) ? (double)p.CostoEstimado : 0d;

            // "precio" ya es el subtotal (precio unitario × cantidad). El servicio
            // se cobra completo como margen; el producto descuenta su costo.
            double margenDe(double precio, double costo, int cant, bool esServicio)
                => esServicio ? precio : (precio - costo * cant);

            // ─── Serie por buckets según granularidad ───
            DateTime InicioBucket(DateTime d) => granularidad switch
            {
                "dia"    => d.Date.AddHours(d.Hour),
                "semana" => d.Date,
                "mes"    => d.Date.AddDays(-(int)((d.DayOfWeek == DayOfWeek.Sunday) ? 6 : (int)d.DayOfWeek - 1)), // lunes de esa semana
                _        => new DateTime(d.Year, d.Month, 1)
            };

            var porBucket = new Dictionary<DateTime, (double Base, double Bordado)>();
            foreach (var d in datos)
            {
                var m = margenDe(d.Precio ?? 0, CostoDe(d.ProductoId), d.Cantidad, d.EsServicio);
                var key = InicioBucket(d.Fecha);
                var (b, bo) = porBucket.GetValueOrDefault(key, (0, 0));
                porBucket[key] = d.EsServicio ? (b, bo + m) : (b + m, bo);
            }

            var serie = new List<PuntoMargen>();
            int numeroBucket = 0;
            for (var cursor = InicioBucket(desde); cursor < hasta;)
            {
                DateTime siguiente = granularidad switch
                {
                    "dia"    => cursor.AddHours(1),
                    "semana" => cursor.AddDays(1),
                    "mes"    => cursor.AddDays(7),
                    _        => cursor.AddMonths(1)
                };
                var (b, bo) = porBucket.GetValueOrDefault(cursor, (0, 0));
                numeroBucket++;
                serie.Add(new PuntoMargen
                {
                    Etiqueta = granularidad switch
                    {
                        "dia"    => cursor.ToString("H00") + "h",
                        "semana" => cursor.ToString("dd/MM"),
                        "mes"    => "Sem " + numeroBucket,
                        _        => cursor.ToString("MMM", Moneda.Cultura)
                    },
                    MargenProducto = MonedaHelper.DesdeDouble(b),
                    MargenBordado = MonedaHelper.DesdeDouble(bo)
                });
                cursor = siguiente;
            }

            // ─── Por producto ───
            var porProducto = datos
                .GroupBy(d => new { d.ProductoId, Nombre = NombreDe(d.ProductoId) })
                .Select(g => new MargenProductoDto
                {
                    Producto = g.Key.Nombre,
                    MargenProducto = MonedaHelper.DesdeDouble(g.Where(x => !x.EsServicio).Sum(x => margenDe(x.Precio ?? 0, CostoDe(x.ProductoId), x.Cantidad, false))),
                    MargenBordado = MonedaHelper.DesdeDouble(g.Where(x => x.EsServicio).Sum(x => margenDe(x.Precio ?? 0, 0, x.Cantidad, true)))
                })
                .OrderByDescending(x => x.Total)
                .ToList();

            return new MargenReporte
            {
                Serie = serie,
                PorProducto = porProducto,
                TotalMargenProducto = MonedaHelper.DesdeDouble(porProducto.Sum(x => (double)x.MargenProducto)),
                TotalMargenBordado = MonedaHelper.DesdeDouble(porProducto.Sum(x => (double)x.MargenBordado))
            };
        }
    }
}
