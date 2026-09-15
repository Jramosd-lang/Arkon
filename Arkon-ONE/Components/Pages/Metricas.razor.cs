using System.Text;
using Arkon_ONE.Services;
using Entidades;
using LogicaNegocio.DTOs;

namespace Arkon_ONE.Components.Pages;

public partial class Metricas
{
    private ResumenDashboard? resumen;
    private GraficasDashboard graficas = new();
    private List<VentaProducto> ventasPorProducto = new();
    private List<TopCliente>    topClientes = new();
    private int rangoDias = 30;
    private int rangoProducto = 30;

    private List<OrdenTrabajo> ordenes = new();
    private List<OrdenTrabajo> todasOrdenes = new();
    private bool cargando = true;
    private int paginaActual = 1;
    private int totalOrdenes = 0;
    private const int PorPagina = 10;
    private string filtroEstado = "";
    private OrdenTrabajo? ordenDetalle;

    protected override async Task OnInitializedAsync()
    {
        resumen      = await DashboardService.ObtenerResumenAsync();
        graficas     = await DashboardService.ObtenerGraficasAsync();
        todasOrdenes = await OrdenService.ObtenerTodosAsync(incluirCancelados: true);
        topClientes  = await DashboardService.ObtenerTopClientesAsync(10);
        await RecargarAnalisisAsync();
        AplicarFiltro();
        cargando = false;
    }

    private List<(string, string, string?, string?)> GetMetricasStats()
    {
        var stats = new List<(string, string, string?, string?)>();
        // Ingresos mes con crecimiento MoM
        var mom    = resumen?.CrecimientoMoM;
        var momSub = mom.HasValue ? $"{(mom.Value >= 0 ? "▲" : "▼")} {Math.Abs(mom.Value):0.#}% vs mes ant." : $"{resumen?.OrdenesMes ?? 0} órdenes";
        var momClr = mom.HasValue ? (mom.Value >= 0 ? "var(--color-success)" : "var(--color-danger)") : null;
        stats.Add(("Ingresos del Mes", "$ " + (resumen?.IngresosMes.ToString("N0") ?? "0"), momSub, momClr));
        // Ticket promedio
        stats.Add(("Ticket Promedio", "$ " + (resumen?.TicketPromedioMes.ToString("N0") ?? "0"), "por orden completada", null));
        // Top producto
        var topProd = ventasPorProducto.FirstOrDefault();
        stats.Add(("Top Producto", topProd is null ? "—" : topProd.Producto.Length > 18 ? topProd.Producto[..18] + "…" : topProd.Producto,
                   topProd is null ? null : $"$ {topProd.IngresoTotal:N0}", "#6366f1"));
        // Clientes activos
        stats.Add(("Clientes Activos", (resumen?.ClientesActivos ?? 0).ToString(), $"{topClientes.Count} con compras", null));
        return stats;
    }

    private async Task CambiarRangoAsync(int dias)
    {
        rangoDias = dias;
        graficas.IngresosUltimos30Dias = await DashboardService.ObtenerIngresosUltimosDiasAsync(dias);
    }

    private async Task RecargarAnalisisAsync()
    {
        DateTime? desde = rangoProducto > 0 ? DateTime.Now.Date.AddDays(-rangoProducto) : null;
        ventasPorProducto = await DashboardService.ObtenerVentasPorProductoAsync(desde, null);
    }

    private async Task ExportarVentasProductoAsync()
    {
        if (!ventasPorProducto.Any()) { Notificacion.MostrarAdvertencia("No hay datos para exportar"); return; }
        var filas = ventasPorProducto.Select(v => new[]
        {
            v.Producto,
            $"{v.CantidadVendida}",
            $"{v.NumeroOrdenes}",
            CsvExporter.Num(v.IngresoTotal),
        });
        var ruta = await CsvExporter.GuardarAsync("ventas_producto",
            new[] { "Producto", "Unidades", "Ordenes", "IngresoTotal" }, filas);
        try { await Share.Default.RequestAsync(new ShareFileRequest { Title = "Análisis de ventas", File = new ShareFile(ruta) }); } catch { }
        Notificacion.MostrarExito($"Exportado ({ventasPorProducto.Count} productos)");
    }

    private void AplicarFiltro()
    {
        var filtradas = string.IsNullOrEmpty(filtroEstado) ? todasOrdenes : todasOrdenes.Where(o => o.Estado == filtroEstado).ToList();
        totalOrdenes = filtradas.Count;
        paginaActual = 1;
        ordenes = filtradas.Take(PorPagina).ToList();
    }

    private async Task RefrescarAsync()
    {
        cargando = true;
        resumen      = await DashboardService.ObtenerResumenAsync();
        graficas     = await DashboardService.ObtenerGraficasAsync();
        todasOrdenes = await OrdenService.ObtenerTodosAsync(incluirCancelados: true);
        topClientes  = await DashboardService.ObtenerTopClientesAsync(10);
        if (rangoDias != 30) graficas.IngresosUltimos30Dias = await DashboardService.ObtenerIngresosUltimosDiasAsync(rangoDias);
        await RecargarAnalisisAsync();
        AplicarFiltro();
        cargando = false;
        Notificacion.MostrarInfo("Datos actualizados");
    }

    private void CargarPagina()
    {
        var filtradas = string.IsNullOrEmpty(filtroEstado) ? todasOrdenes : todasOrdenes.Where(o => o.Estado == filtroEstado).ToList();
        ordenes = filtradas.Skip((paginaActual - 1) * PorPagina).Take(PorPagina).ToList();
    }

    private void PaginaAnterior() { if (paginaActual > 1) { paginaActual--; CargarPagina(); } }
    private void PaginaSiguiente() { if (paginaActual * PorPagina < totalOrdenes) { paginaActual++; CargarPagina(); } }

    private async Task VerDetalleAsync(int id) { ordenDetalle = await OrdenService.ObtenerPorIdAsync(id); }

    private async Task ExportarCsvAsync()
    {
        var filtradas = string.IsNullOrEmpty(filtroEstado) ? todasOrdenes : todasOrdenes.Where(o => o.Estado == filtroEstado).ToList();
        var filas = filtradas.Select(o => new[]
        {
            o.Numero,
            CsvExporter.Fecha(o.FechaCreacion),
            o.Cliente is null ? "" : $"{o.Cliente.PrimerNombre} {o.Cliente.PrimerApellido}",
            o.TipoOrden,
            o.Estado,
            o.Prioridad,
            o.MetodoPago ?? "",
            CsvExporter.Num(o.SubtotalMonto ?? 0),
            CsvExporter.Num(o.AnticipoPagado ?? 0),
            CsvExporter.Num(o.TotalMonto ?? 0),
        });
        var ruta = await CsvExporter.GuardarAsync("ordenes",
            new[] { "Numero", "Fecha", "Cliente", "Tipo", "Estado", "Prioridad", "MetodoPago", "Subtotal", "Anticipo", "Total" },
            filas);
        try { await Share.Default.RequestAsync(new ShareFileRequest { Title = "Exportar órdenes", File = new ShareFile(ruta) }); } catch { }
        Notificacion.MostrarExito($"Exportadas {filtradas.Count} órdenes");
    }

    private int GetPctOrdenes(int valor)
    {
        var total = Math.Max((resumen?.OrdenesCompletadas ?? 0) + (resumen?.OrdenenesPendientes ?? 0) + (resumen?.OrdenesEnProceso ?? 0), 1);
        return (int)Math.Round(valor * 100.0 / total);
    }

    // ------- SVG Chart helpers -------
    private static string F(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private string BuildLineChart(List<PuntoSerie> puntos, string stroke, string fill, int width, int height)
    {
        if (puntos is null || puntos.Count == 0)
            return "<p style='color:#94a3b8; font-size:0.8125rem; text-align:center; padding:2rem 0;'>Sin datos disponibles.</p>";
        var max = Math.Max((double)puntos.Max(p => p.Valor), 1);
        var n = puntos.Count;
        int padL = 45, padR = 10, padT = 10, padB = 25;
        var plotW = width - padL - padR; var plotH = height - padT - padB;
        var points = new StringBuilder(); var area = new StringBuilder();
        area.Append($"{padL},{padT + plotH} ");
        for (int i = 0; i < n; i++)
        {
            var x = padL + (n == 1 ? plotW / 2.0 : (plotW * i / (double)(n - 1)));
            var y = padT + plotH - (plotH * (double)puntos[i].Valor / max);
            points.Append($"{F(x)},{F(y)} "); area.Append($"{F(x)},{F(y)} ");
        }
        area.Append($"{padL + plotW},{padT + plotH}");
        var sb = new StringBuilder();
        sb.Append($"<svg viewBox='0 0 {width} {height}' style='width:100%; height:auto; display:block;' xmlns='http://www.w3.org/2000/svg'>");
        for (int g = 0; g <= 4; g++) { var gy = padT + plotH * g / 4.0; sb.Append($"<line x1='{padL}' y1='{F(gy)}' x2='{padL + plotW}' y2='{F(gy)}' stroke='#e2e8f0' stroke-width='1' />"); }
        sb.Append($"<text x='{padL - 4}' y='{padT + 8}' font-size='10' fill='#94a3b8' text-anchor='end'>${max.ToString("N0")}</text>");
        sb.Append($"<text x='{padL - 4}' y='{padT + plotH}' font-size='10' fill='#94a3b8' text-anchor='end'>$0</text>");
        sb.Append($"<polygon points='{area.ToString().TrimEnd()}' fill='{fill}' opacity='0.35' />");
        sb.Append($"<polyline points='{points.ToString().TrimEnd()}' fill='none' stroke='{stroke}' stroke-width='2.5' stroke-linejoin='round' />");
        var indices = n <= 6 ? Enumerable.Range(0, n).ToArray() : new[] { 0, n / 4, n / 2, (3 * n) / 4, n - 1 };
        foreach (var i in indices) { var x = padL + (n == 1 ? plotW / 2.0 : (plotW * i / (double)(n - 1))); sb.Append($"<text x='{F(x)}' y='{padT + plotH + 15}' font-size='10' fill='#94a3b8' text-anchor='middle'>{System.Net.WebUtility.HtmlEncode(puntos[i].Etiqueta)}</text>"); }
        sb.Append("</svg>"); return sb.ToString();
    }

    private string BuildBarChart(List<PuntoSerie> puntos, string color, int width, int height)
    {
        if (puntos is null || puntos.Count == 0)
            return "<p style='color:#94a3b8; font-size:0.8125rem; text-align:center; padding:2rem 0;'>Sin datos disponibles.</p>";
        var max = Math.Max((double)puntos.Max(p => p.Valor), 1);
        var n = puntos.Count;
        int padL = 40, padR = 10, padT = 10, padB = 25;
        var plotW = width - padL - padR; var plotH = height - padT - padB;
        var gap = 4.0; var barW = (plotW - gap * (n - 1)) / n;
        var sb = new StringBuilder();
        sb.Append($"<svg viewBox='0 0 {width} {height}' style='width:100%; height:auto; display:block;' xmlns='http://www.w3.org/2000/svg'>");
        for (int g = 0; g <= 4; g++) { var gy = padT + plotH * g / 4.0; sb.Append($"<line x1='{padL}' y1='{F(gy)}' x2='{padL + plotW}' y2='{F(gy)}' stroke='#e2e8f0' stroke-width='1' />"); }
        sb.Append($"<text x='{padL - 4}' y='{padT + 8}' font-size='10' fill='#94a3b8' text-anchor='end'>${max.ToString("N0")}</text>");
        for (int i = 0; i < n; i++) { var val = (double)puntos[i].Valor; var h = plotH * val / max; var x = padL + i * (barW + gap); var y = padT + plotH - h; sb.Append($"<rect x='{F(x)}' y='{F(y)}' width='{F(barW)}' height='{F(Math.Max(h, 0))}' fill='{color}' rx='3' />"); sb.Append($"<text x='{F(x + barW / 2)}' y='{padT + plotH + 15}' font-size='10' fill='#94a3b8' text-anchor='middle'>{System.Net.WebUtility.HtmlEncode(puntos[i].Etiqueta)}</text>"); }
        sb.Append("</svg>"); return sb.ToString();
    }
}
