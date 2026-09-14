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

            var totalesHoy = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= hoy
                         && o.FechaCreacion < manana
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            var ingresosHoy = totalesHoy.Sum();
            var ordenesHoy = totalesHoy.Count;

            var totalesMes = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicioMes
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            var ingresosMes = totalesMes.Sum();
            var ordenesMes  = totalesMes.Count;
            var ticketMes   = ordenesMes > 0 ? ingresosMes / ordenesMes : 0m;

            var inicioMesAnt = inicioMes.AddMonths(-1);
            var totalesMesAnt = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicioMesAnt
                         && o.FechaCreacion <  inicioMes
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            var ingresosMesAnt = totalesMesAnt.Sum();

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

            var datos = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= desde
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .Select(o => new { o.FechaCreacion, Total = o.TotalMonto!.Value })
                .ToListAsync();

            var agrupado = datos
                .GroupBy(d => d.FechaCreacion.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Total));

            var serie = new List<PuntoSerie>();
            for (int i = 0; i < dias; i++)
            {
                var dia = desde.AddDays(i);
                serie.Add(new PuntoSerie
                {
                    Etiqueta = dia.ToString("dd/MM"),
                    Valor = agrupado.TryGetValue(dia, out var v) ? v : 0m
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

            var datos = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicio
                         && o.TotalMonto.HasValue
                         && TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado))
                .Select(o => new { o.FechaCreacion, Total = o.TotalMonto!.Value })
                .ToListAsync();

            var agrupado = datos
                .GroupBy(d => new { d.FechaCreacion.Year, d.FechaCreacion.Month })
                .ToDictionary(g => (g.Key.Year, g.Key.Month), g => g.Sum(x => x.Total));

            var serie = new List<PuntoSerie>();
            for (int i = 0; i < meses; i++)
            {
                var m = inicio.AddMonths(i);
                serie.Add(new PuntoSerie
                {
                    Etiqueta = m.ToString("MMM yy"),
                    Valor = agrupado.TryGetValue((m.Year, m.Month), out var v) ? v : 0m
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
            var query = context.ItemsOrdenTrabajo
                .Include(i => i.OrdenTrabajo)
                .Where(i => TiposVenta.Contains(i.OrdenTrabajo.TipoOrden)
                         && EstadosVendidos.Contains(i.OrdenTrabajo.Estado));

            if (desde.HasValue)
                query = query.Where(i => i.OrdenTrabajo.FechaCreacion >= desde.Value);
            if (hasta.HasValue)
                query = query.Where(i => i.OrdenTrabajo.FechaCreacion < hasta.Value);

            var data = await query
                .Select(i => new
                {
                    i.Descripcion,
                    i.Cantidad,
                    i.PrecioUnitario,
                    i.SubtotalMonto,
                    i.OrdenTrabajoId,
                    i.ProductoId,
                    i.VarianteProductoId,
                    i.Talla,
                    i.Color
                })
                .ToListAsync();

            // Agrupar por (producto, variante, talla, color) para que tops muestre cada variante aparte
            return data
                .GroupBy(x => new
                {
                    ProdKey = x.ProductoId?.ToString() ?? ("desc:" + (x.Descripcion ?? "").Trim().ToLowerInvariant()),
                    x.VarianteProductoId,
                    Talla = (x.Talla ?? "").Trim(),
                    Color = (x.Color ?? "").Trim()
                })
                .Select(g =>
                {
                    var first = g.First();
                    var nombre = string.IsNullOrWhiteSpace(first.Descripcion) ? "(sin nombre)" : first.Descripcion.Trim();
                    // Si la descripción no trae ya el detalle de variante, anéxalo
                    if (!nombre.Contains('(') && (!string.IsNullOrEmpty(g.Key.Talla) || !string.IsNullOrEmpty(g.Key.Color)))
                    {
                        var parts = new List<string>();
                        if (!string.IsNullOrEmpty(g.Key.Talla)) parts.Add($"Talla {g.Key.Talla}");
                        if (!string.IsNullOrEmpty(g.Key.Color)) parts.Add(g.Key.Color);
                        nombre += $" ({string.Join(" · ", parts)})";
                    }
                    return new VentaProducto
                    {
                        Producto = nombre,
                        CantidadVendida = g.Sum(x => x.Cantidad),
                        IngresoTotal = g.Sum(x => x.SubtotalMonto ?? (x.PrecioUnitario * x.Cantidad)),
                        NumeroOrdenes = g.Select(x => x.OrdenTrabajoId).Distinct().Count()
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
                .Include(o => o.Cliente)
                .Where(o => TiposVenta.Contains(o.TipoOrden)
                         && EstadosVendidos.Contains(o.Estado)
                         && o.ClienteId.HasValue
                         && o.TotalMonto.HasValue);

            if (desde.HasValue)
                query = query.Where(o => o.FechaCreacion >= desde.Value);

            var datos = await query
                .Select(o => new
                {
                    ClienteId  = o.ClienteId!.Value,
                    Nombre     = o.Cliente!.PrimerNombre + " " + o.Cliente.PrimerApellido,
                    Total      = o.TotalMonto!.Value
                })
                .ToListAsync();

            return datos
                .GroupBy(o => new { o.ClienteId, o.Nombre })
                .Select(g => new TopCliente
                {
                    Nombre        = g.Key.Nombre.Trim(),
                    NumeroOrdenes = g.Count(),
                    IngresoTotal  = g.Sum(x => x.Total),
                    TicketPromedio = g.Count() > 0 ? g.Sum(x => x.Total) / g.Count() : 0m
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
                .Include(i => i.OrdenTrabajo)
                .Where(i => i.OrdenTrabajo.FechaCreacion >= desde
                         && TiposVenta.Contains(i.OrdenTrabajo.TipoOrden)
                         && EstadosVendidos.Contains(i.OrdenTrabajo.Estado));

            if (productoId.HasValue)
                query = query.Where(i => i.ProductoId == productoId.Value);
            if (varianteId.HasValue)
                query = query.Where(i => i.VarianteProductoId == varianteId.Value);

            var data = await query
                .Select(i => new {
                    Fecha    = i.OrdenTrabajo.FechaCreacion,
                    i.Cantidad,
                    Ingreso  = i.SubtotalMonto ?? (i.PrecioUnitario * i.Cantidad)
                })
                .ToListAsync();

            var agrupado = data
                .GroupBy(d => d.Fecha.Date)
                .ToDictionary(
                    g => g.Key,
                    g => new { Cantidad = g.Sum(x => x.Cantidad), Ingreso = g.Sum(x => x.Ingreso) });

            return Enumerable.Range(0, dias)
                .Select(i =>
                {
                    var dia = desde.AddDays(i);
                    agrupado.TryGetValue(dia, out var v);
                    return new PuntoSerieProducto
                    {
                        Etiqueta = dia.ToString("dd/MM"),
                        Cantidad = v?.Cantidad ?? 0,
                        Ingreso  = v?.Ingreso  ?? 0m
                    };
                })
                .ToList();
        }
    }
}
