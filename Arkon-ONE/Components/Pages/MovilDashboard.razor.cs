using LogicaNegocio.DTOs;
using System.Globalization;

namespace Arkon_ONE.Components.Pages;

public partial class MovilDashboard
{
    private bool cargando = true;
    private bool cargandoDetalle = false;

    private List<DateTime> fechas = new();
    private Dictionary<DateTime, ReporteDiario> reportesCache = new();
    private ReporteDiario? detalleActivo = null;
    private DateTime fechaDetalle;

    protected override async Task OnInitializedAsync()
    {
        if (GlobalState.UsuarioActual == null) { Nav.NavigateTo("/login"); return; }
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        cargando = true;
        reportesCache.Clear();

        // Reportes desde la base de datos local (sin Firebase)
        fechas = await ReporteService.ObtenerFechasConReporteAsync(30);

        // Pre-cargar los reportes (secuencial sobre la BD local)
        foreach (var f in fechas)
        {
            var r = await ReporteService.ObtenerPorFechaAsync(f);
            if (r is not null) reportesCache[f] = r;
        }

        cargando = false;
    }

    private async Task AbrirDetalleAsync(DateTime fecha)
    {
        fechaDetalle = fecha;

        // Usar cache si ya lo tenemos
        if (reportesCache.TryGetValue(fecha, out var cached))
        {
            detalleActivo = cached;
            return;
        }

        cargandoDetalle = true;
        detalleActivo = new ReporteDiario(); // placeholder para mostrar la vista detalle con loader
        detalleActivo = await ReporteService.ObtenerPorFechaAsync(fecha);
        cargandoDetalle = false;
    }

    private void Volver() => detalleActivo = null;

    private string FechaDetalle(string fechaStr)
    {
        if (DateTime.TryParseExact(fechaStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.ToString("dddd, d 'de' MMMM 'de' yyyy", new CultureInfo("es-CO"));
        return fechaStr;
    }
}
