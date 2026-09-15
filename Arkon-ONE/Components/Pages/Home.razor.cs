using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using LogicaNegocio.Servicios;

namespace Arkon_ONE.Components.Pages;

public partial class Home
{
    private ResumenDashboard resumen = new();
    private GraficasDashboard graficas = new();
    private List<PuntoSerie> ingresos14Dias = new();
    private List<OrdenTrabajo> ordenesRecientes = new();
    private List<OrdenTrabajo> ordenesActivas   = new();
    private List<ExistenciaInventario> productosBajoStock = new();
    private bool cargando = true;

    protected override async Task OnInitializedAsync()
    {
        // Solo Admin (RolId = 1) puede ver el dashboard
        var u = GlobalState.UsuarioActual;
        if (u == null) { Nav.NavigateTo("/login"); return; }

        if (u.RolId != 1)
        {
            // Redirigir a la primera sección relevante según rol
            var destino = u.RolId switch
            {
                2 => "/pedidos",      // Vendedor
                3 => "/inventario",   // Almacenero
                4 => "/pedidos",      // Gerente
                _ => "/pedidos"
            };
            Nav.NavigateTo(destino);
            return;
        }

        Nav.LocationChanged += OnLocationChanged;
        await CargarAsync();
    }

    private async void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        try
        {
            if (new Uri(e.Location).AbsolutePath == "/")
            {
                await CargarAsync();
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Home] Carga al navegar falló: {ex}");
        }
    }

    private async Task CargarAsync()
    {
        resumen        = await DashboardService.ObtenerResumenAsync();
        ingresos14Dias = await DashboardService.ObtenerIngresosUltimosDiasAsync(14);
        var todasCargadas = await OrdenTrabajoService.ObtenerTodosAsync();
        productosBajoStock = await InventarioService.ObtenerBajoStockAsync();
        var todas     = todasCargadas.Where(o => o.TipoOrden != TipoOrden.Cotizacion).ToList();
        // Cola activa: pendientes + en proceso (más recientes primero, urgentes al tope)
        ordenesActivas  = todas
            .Where(o => o.Estado == EstadoOrden.Pendiente || o.Estado == EstadoOrden.EnProceso)
            .OrderByDescending(o => o.Prioridad is "alta" or "urgente")
            .ThenByDescending(o => o.FechaCreacion)
            .Take(8)
            .ToList();
        // Actividad: últimas completadas/entregadas
        ordenesRecientes = todas
            .Where(o => o.Estado == EstadoOrden.Completado || o.Estado == EstadoOrden.Entregado)
            .OrderByDescending(o => o.FechaCreacion)
            .Take(6)
            .ToList();
        cargando = false;
    }

    public void Dispose() => Nav.LocationChanged -= OnLocationChanged;

    private List<(string, string, string, string)> GetHomeStats()
    {
        return new List<(string, string, string, string)>
        {
            ("Ingresos hoy", $"$ {resumen.IngresosHoy:N0}", $"{resumen.OrdenesHoy} orden(es)", ""),
            ("Ingresos mes", $"$ {resumen.IngresosMes:N0}", $"{resumen.OrdenesMes} completadas", "var(--color-success)"),
            ("Clientes activos", resumen.ClientesActivos.ToString(), "", ""),
            ("Productos", resumen.ProductosActivos.ToString(), resumen.ProductosBajoStock > 0 ? $"{resumen.ProductosBajoStock} bajo stock" : "", resumen.ProductosBajoStock > 0 ? "var(--color-danger)" : ""),
        };
    }

    private int PorcentajeEstado(int valor)
    {
        var total = resumen.OrdenenesPendientes + resumen.OrdenesEnProceso + resumen.OrdenesCompletadas;
        if (total == 0) return 0;
        return (int)Math.Round((double)valor / total * 100);
    }

    private string EstadoBadgeClass(string? estado) => estado switch
    {
        EstadoOrden.Pendiente  => "badge-sm-pend",
        EstadoOrden.EnProceso  => "badge-sm-proc",
        EstadoOrden.Completado or EstadoOrden.Entregado => "badge-sm-done",
        _ => "badge-sm-other"
    };

    // ------- SVG Chart helpers -------
    private static string F(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private string BuildLineChart(List<PuntoSerie> puntos, string stroke, string fill, int width, int height)
    {
        if (puntos is null || puntos.Count == 0)
            return "<p style='color:var(--color-text-tertiary); font-size:13px; text-align:center; padding:2rem 0;'>Sin datos disponibles.</p>";

        var max = Math.Max((double)puntos.Max(p => p.Valor), 1);
        var n = puntos.Count;
        int padL = 40, padR = 10, padT = 10, padB = 25;
        var plotW = width - padL - padR;
        var plotH = height - padT - padB;
        var points = new System.Text.StringBuilder();
        var area = new System.Text.StringBuilder();
        area.Append($"{padL},{padT + plotH} ");
        for (int i = 0; i < n; i++)
        {
            var x = padL + (n == 1 ? plotW / 2.0 : (plotW * i / (double)(n - 1)));
            var y = padT + plotH - (plotH * (double)puntos[i].Valor / max);
            points.Append($"{F(x)},{F(y)} ");
            area.Append($"{F(x)},{F(y)} ");
        }
        area.Append($"{padL + plotW},{padT + plotH}");

        var sb = new System.Text.StringBuilder();
        sb.Append($"<svg viewBox='0 0 {width} {height}' style='width:100%; height:auto; display:block;' xmlns='http://www.w3.org/2000/svg'>");
        for (int g = 0; g <= 4; g++)
        {
            var gy = padT + plotH * g / 4.0;
            sb.Append($"<line x1='{padL}' y1='{F(gy)}' x2='{padL + plotW}' y2='{F(gy)}' stroke='#e2e8f0' stroke-width='1' />");
        }
        sb.Append($"<text x='{padL - 4}' y='{padT + 8}' font-size='9' fill='#94a3b8' text-anchor='end'>${max.ToString("N0")}</text>");
        sb.Append($"<text x='{padL - 4}' y='{padT + plotH}' font-size='9' fill='#94a3b8' text-anchor='end'>$0</text>");
        sb.Append($"<polygon points='{area.ToString().TrimEnd()}' fill='{fill}' opacity='0.35' />");
        sb.Append($"<polyline points='{points.ToString().TrimEnd()}' fill='none' stroke='{stroke}' stroke-width='2' stroke-linejoin='round' />");

        var indices = n <= 6 ? Enumerable.Range(0, n).ToArray() : new[] { 0, n / 4, n / 2, (3 * n) / 4, n - 1 };
        foreach (var i in indices)
        {
            var x = padL + (n == 1 ? plotW / 2.0 : (plotW * i / (double)(n - 1)));
            sb.Append($"<text x='{F(x)}' y='{padT + plotH + 14}' font-size='9' fill='#94a3b8' text-anchor='middle'>{System.Net.WebUtility.HtmlEncode(puntos[i].Etiqueta)}</text>");
        }
        sb.Append("</svg>");
        return sb.ToString();
    }

    private string BuildBarChart(List<PuntoSerie> puntos, string color, int width, int height)
    {
        if (puntos is null || puntos.Count == 0)
            return "<p style='color:var(--color-text-tertiary); font-size:13px; text-align:center; padding:2rem 0;'>Sin datos disponibles.</p>";

        var max = Math.Max((double)puntos.Max(p => p.Valor), 1);
        var n = puntos.Count;
        int padL = 35, padR = 10, padT = 10, padB = 25;
        var plotW = width - padL - padR;
        var plotH = height - padT - padB;
        var gap = 4.0;
        var barW = (plotW - gap * (n - 1)) / n;

        var sb = new System.Text.StringBuilder();
        sb.Append($"<svg viewBox='0 0 {width} {height}' style='width:100%; height:auto; display:block;' xmlns='http://www.w3.org/2000/svg'>");
        for (int g = 0; g <= 4; g++)
        {
            var gy = padT + plotH * g / 4.0;
            sb.Append($"<line x1='{padL}' y1='{F(gy)}' x2='{padL + plotW}' y2='{F(gy)}' stroke='#e2e8f0' stroke-width='1' />");
        }
        sb.Append($"<text x='{padL - 4}' y='{padT + 8}' font-size='9' fill='#94a3b8' text-anchor='end'>${max.ToString("N0")}</text>");

        for (int i = 0; i < n; i++)
        {
            var val = (double)puntos[i].Valor;
            var h = plotH * val / max;
            var x = padL + i * (barW + gap);
            var y = padT + plotH - h;
            sb.Append($"<rect x='{F(x)}' y='{F(y)}' width='{F(barW)}' height='{F(Math.Max(h, 0))}' fill='{color}' rx='3' />");
            sb.Append($"<text x='{F(x + barW / 2)}' y='{padT + plotH + 14}' font-size='9' fill='#94a3b8' text-anchor='middle'>{System.Net.WebUtility.HtmlEncode(puntos[i].Etiqueta)}</text>");
        }
        sb.Append("</svg>");
        return sb.ToString();
    }
}
