using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using Microsoft.AspNetCore.Components;

namespace Arkon_ONE.Components.Pages;

public partial class AnalisisProductos
{
    private List<Producto> productos = new();
    private List<PuntoSerieProducto> serie = new();
    private bool cargando = true;
    private int dias = 30;
    private string metrica = "cantidad";
    private string filtroNombre = "";
    private string filtroColor  = "";
    private string filtroTalla  = "";
    private int? seleccionadoId = null;
    private int? seleccionadaVariante = null;
    private int chartKey = 0;

    private readonly System.Timers.Timer filtroTimer = new(300) { AutoReset = false };
    private List<string> coloresDisponibles = new();
    private List<string> tallasDisponibles = new();
    private List<Producto> productosFiltrados = new();
    private Producto? productoSeleccionado;
    private VarianteProducto? varianteSeleccionada;
    private List<VarianteProducto> variantesProductoSeleccionado = new();
    private string nombreSeleccionado = "Todos los productos";

    private IEnumerable<string> ColoresDisponibles => coloresDisponibles;

    private IEnumerable<string> TallasDisponibles => tallasDisponibles;


    private string NombreSeleccionado
    {
        get
        {
            if (seleccionadoId == null) return "Todos los productos";
            var p = productoSeleccionado;
            if (p == null) return "Producto";
            if (seleccionadaVariante == null) return p.Nombre;
            var v = varianteSeleccionada;
            return v != null ? $"{p.Nombre} â€” {v.Nombre}" : p.Nombre;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        if (GlobalState.UsuarioActual == null) { Nav.NavigateTo("/login"); return; }
        filtroTimer.Elapsed += FiltroTimerElapsed;
        productos = await ProductoService.ObtenerActivosConVariantesAsync();
        RecalcularFiltros();
        await CargarSerieAsync();
        cargando = false;
    }

    private void OnFiltroNombreInput(ChangeEventArgs args)
    {
        filtroNombre = args.Value?.ToString() ?? string.Empty;
        filtroTimer.Stop();
        filtroTimer.Start();
    }

    private void OnFiltroColorChanged(ChangeEventArgs args)
    {
        filtroColor = args.Value?.ToString() ?? string.Empty;
        RecalcularFiltros();
    }

    private void OnFiltroTallaChanged(ChangeEventArgs args)
    {
        filtroTalla = args.Value?.ToString() ?? string.Empty;
        RecalcularFiltros();
    }

    private async void FiltroTimerElapsed(object? sender, System.Timers.ElapsedEventArgs args)
    {
        try
        {
            await InvokeAsync(() =>
            {
                RecalcularFiltros();
                StateHasChanged();
            });
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[AnalisisProductos] FiltroTimer: {ex}");
        }
    }

    private void RecalcularFiltros()
    {
        var variantesActivas = productos
            .SelectMany(p => p.Variantes ?? Enumerable.Empty<VarianteProducto>())
            .Where(v => v.Estado == Estado.Activo)
            .ToList();

        coloresDisponibles = variantesActivas
            .Select(v => v.Color)
            .Where(c => !string.IsNullOrEmpty(c))
            .Select(c => c!)
            .Distinct()
            .OrderBy(c => c)
            .ToList();
        tallasDisponibles = variantesActivas
            .Select(v => v.Talla)
            .Where(t => !string.IsNullOrEmpty(t))
            .Select(t => t!)
            .Distinct()
            .OrderBy(t => t)
            .ToList();

        productosFiltrados = productos.Where(p =>
        {
            var variantes = p.Variantes?.Where(v => v.Estado == Estado.Activo).ToList() ?? new List<VarianteProducto>();
            return (string.IsNullOrWhiteSpace(filtroNombre)
                    || p.Nombre.Contains(filtroNombre, StringComparison.OrdinalIgnoreCase)
                    || (p.CodigoSku?.Contains(filtroNombre, StringComparison.OrdinalIgnoreCase) ?? false))
                && (string.IsNullOrWhiteSpace(filtroColor) || variantes.Any(v => v.Color == filtroColor))
                && (string.IsNullOrWhiteSpace(filtroTalla) || variantes.Any(v => v.Talla == filtroTalla));
        }).ToList();
    }

    private void ActualizarSeleccion()
    {
        productoSeleccionado = productos.FirstOrDefault(p => p.Id == seleccionadoId);
        variantesProductoSeleccionado = productoSeleccionado?.Variantes?
            .Where(v => v.Estado == Estado.Activo)
            .ToList() ?? new List<VarianteProducto>();
        varianteSeleccionada = variantesProductoSeleccionado.FirstOrDefault(v => v.Id == seleccionadaVariante);
        nombreSeleccionado = productoSeleccionado is null
            ? "Todos los productos"
            : varianteSeleccionada is null ? productoSeleccionado.Nombre : $"{productoSeleccionado.Nombre} - {varianteSeleccionada.Nombre}";
    }

    private async Task CargarSerieAsync()
    {
        chartKey++;
        serie = await DashboardService.ObtenerSerieTemporalProductoAsync(seleccionadoId, seleccionadaVariante, dias);
    }

    private async Task CambiarRangoAsync(int d)   { dias = d; await CargarSerieAsync(); }
    private async Task CambiarMetrica(string m)   { metrica = m; chartKey++; }

    private async Task SeleccionarTodosAsync()
    {
        seleccionadoId = null; seleccionadaVariante = null;
        ActualizarSeleccion();
        await CargarSerieAsync();
    }

    private async Task SeleccionarProductoAsync(Producto p)
    {
        seleccionadoId = p.Id; seleccionadaVariante = null;
        ActualizarSeleccion();
        await CargarSerieAsync();
    }

    private async Task SeleccionarVarianteAsync(Producto p, VarianteProducto v)
    {
        seleccionadoId = p.Id; seleccionadaVariante = v.Id;
        ActualizarSeleccion();
        await CargarSerieAsync();
    }

    public void Dispose()
    {
        filtroTimer.Elapsed -= FiltroTimerElapsed;
        filtroTimer.Dispose();
    }

    private static string F(double v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private string BuildAnimatedChart(List<PuntoSerieProducto> puntos, bool usarIngreso)
    {
        if (puntos == null || puntos.Count == 0 || puntos.All(p => (usarIngreso ? (double)p.Ingreso : p.Cantidad) == 0))
            return "<div style='display:flex;align-items:center;justify-content:center;height:220px;color:var(--color-text-secondary);font-size:0.875rem;'>Sin ventas en este periodo.</div>";

        var valores = puntos.Select(p => usarIngreso ? (double)p.Ingreso : p.Cantidad).ToList();
        var max  = Math.Max(valores.Max(), 1.0);
        var n    = puntos.Count;
        int W = 700, H = 240, padL = 48, padR = 16, padT = 16, padB = 28;
        var plotW = W - padL - padR;
        var plotH = H - padT - padB;

        var pts   = new System.Text.StringBuilder();
        var area  = new System.Text.StringBuilder();
        area.Append($"{F(padL)},{F(padT + plotH)} ");

        for (int i = 0; i < n; i++)
        {
            var x = padL + (n == 1 ? plotW / 2.0 : plotW * i / (double)(n - 1));
            var y = padT + plotH - plotH * valores[i] / max;
            pts.Append($"{F(x)},{F(y)} ");
            area.Append($"{F(x)},{F(y)} ");
        }
        area.Append($"{F(padL + plotW)},{F(padT + plotH)}");

        var sb = new System.Text.StringBuilder();
        sb.Append($"<svg viewBox='0 0 {W} {H}' style='width:100%;height:auto;display:block;' xmlns='http://www.w3.org/2000/svg'>");

        // Grid lines
        for (int g = 0; g <= 4; g++)
        {
            var gy = padT + plotH * g / 4.0;
            sb.Append($"<line x1='{padL}' y1='{F(gy)}' x2='{padL + plotW}' y2='{F(gy)}' stroke='#e2e8f0' stroke-width='1'/>");
            var lbl = usarIngreso ? "$" + (max * (4 - g) / 4.0).ToString("N0") : ((int)(max * (4 - g) / 4.0)).ToString();
            sb.Append($"<text x='{padL - 4}' y='{F(gy + 4)}' font-size='10' fill='#94a3b8' text-anchor='end'>{lbl}</text>");
        }

        // Gradient fill + animated line
        var gradId = "apGrad" + chartKey;
        sb.Append($"<defs><linearGradient id='{gradId}' x1='0' y1='0' x2='0' y2='1'><stop offset='0%' stop-color='#004d5e' stop-opacity='0.18'/><stop offset='100%' stop-color='#004d5e' stop-opacity='0'/></linearGradient></defs>");
        sb.Append($"<polygon points='{area.ToString().TrimEnd()}' fill='url(#{gradId})'/>");
        sb.Append($"<polyline class='ap-chart-polyline' points='{pts.ToString().TrimEnd()}' fill='none' stroke='#004d5e' stroke-width='2.5' stroke-linejoin='round' stroke-linecap='round'/>");

        // Dots en puntos con valor > 0
        for (int i = 0; i < n; i++)
        {
            if (valores[i] <= 0) continue;
            var x = padL + (n == 1 ? plotW / 2.0 : plotW * i / (double)(n - 1));
            var y = padT + plotH - plotH * valores[i] / max;
            sb.Append($"<circle cx='{F(x)}' cy='{F(y)}' r='3' fill='#004d5e' opacity='0.85'/>");
        }

        // X labels (solo algunos para no saturar)
        var idxLabels = n <= 8 ? Enumerable.Range(0, n).ToList()
            : new[] { 0, n / 5, 2 * n / 5, 3 * n / 5, 4 * n / 5, n - 1 }.Distinct().ToList();
        foreach (var i in idxLabels)
        {
            var x = padL + (n == 1 ? plotW / 2.0 : plotW * i / (double)(n - 1));
            sb.Append($"<text x='{F(x)}' y='{H - 6}' font-size='10' fill='#94a3b8' text-anchor='middle'>{System.Net.WebUtility.HtmlEncode(puntos[i].Etiqueta)}</text>");
        }

        sb.Append("</svg>");
        return sb.ToString();
    }
}
