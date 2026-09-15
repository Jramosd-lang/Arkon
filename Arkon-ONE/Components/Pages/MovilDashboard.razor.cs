using LogicaNegocio.DTOs;
using System.Globalization;

namespace Arkon_ONE.Components.Pages;

public partial class MovilDashboard
{
    private bool firebaseConfigurado;
    private bool cargando = true;
    private bool cargandoDetalle = false;

    private List<DateTime> fechas = new();
    private Dictionary<DateTime, ReporteDiario> reportesCache = new();
    private ReporteDiario? detalleActivo = null;
    private DateTime fechaDetalle;

    protected override async Task OnInitializedAsync()
    {
        if (GlobalState.UsuarioActual == null) { Nav.NavigateTo("/login"); return; }
        firebaseConfigurado = FirebaseService.EstaConfigurado();
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        cargando = true;
        reportesCache.Clear();

        fechas = await FirebaseService.ListarFechasConReporteAsync(30);

        // Pre-cargar todos los reportes en paralelo para llenar la tabla
        if (fechas.Any())
        {
            var tareas = fechas.Select(async f =>
            {
                var r = await FirebaseService.ObtenerReporteDiarioAsync(f);
                return (f, r);
            });
            var resultados = await Task.WhenAll(tareas);
            foreach (var (f, r) in resultados)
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
        detalleActivo = await FirebaseService.ObtenerReporteDiarioAsync(fecha);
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
