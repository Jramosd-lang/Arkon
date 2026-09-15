using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using Microsoft.Maui.Storage;

namespace Arkon_ONE.Components.Pages;

public partial class Caja
{
    private decimal totalDiario;
    private decimal totalEfectivo;
    private decimal totalTarjeta;
    private decimal totalOtros;
    private int cantidadOrdenes;
    private Dictionary<string, decimal> desglose = new();
    private List<OrdenTrabajo> ordenesHoy = new();
    private bool cargando = true;

    // ─── Cerrar Caja ───
    private bool mostrarConfirmCerrar = false;
    private bool mostrarPinModal      = false;
    private bool cerrando             = false;
    private bool cajaYaCerrada        = false;
    private DateTime fechaDia         = DateTime.Today;
    private bool exitoCierre          = false;
    private bool firebaseConfigurado;
    private string mensajeCierre       = "";

    // ─── PIN ───
    private string pinInput  = "";
    private string errorPin  = "";

    // ─── Cierre extra ───
    private string observacionesCierre = "";
    private List<IncidenteDto> incidentes = new();

    // ─── Historial Firebase ───
    private bool mostrarHistorial   = false;
    private bool cargandoHistorial  = false;
    private List<DateTime> fechasConReporte = new();
    private ReporteDiario? reporteDetalle;

    protected override async Task OnInitializedAsync()
    {
        firebaseConfigurado = FirebaseService.EstaConfigurado();
        fechaDia = DateTime.Today;
        cajaYaCerrada = Preferences.Get($"cierre_caja_{fechaDia:yyyy-MM-dd}", false);
        totalDiario     = await CajaService.ObtenerTotalDiarioAsync(fechaDia);
        totalEfectivo   = await CajaService.ObtenerTotalEfectivoAsync(fechaDia);
        totalTarjeta    = await CajaService.ObtenerTotalTarjetaAsync(fechaDia);
        totalOtros      = totalDiario - totalEfectivo - totalTarjeta;
        if (totalOtros < 0) totalOtros = 0;
        cantidadOrdenes = await CajaService.ObtenerCantidadOrdenesAsync(fechaDia);
        desglose        = await CajaService.ObtenerDesglosePorMetodoPagoAsync(fechaDia);
        ordenesHoy      = await OrdenTrabajoService.ObtenerPorFechaAsync(fechaDia);
        cargando        = false;
    }

    private void AbrirConfirmCerrar()
    {
        mensajeCierre        = "";
        pinInput             = "";
        errorPin             = "";
        observacionesCierre  = "";
        incidentes           = new();
        mostrarPinModal      = true;   // PIN primero
    }

    private async Task PulsarPinCierre(string d)
    {
        if (pinInput.Length >= 4) return;
        errorPin  = "";
        pinInput += d;
        if (pinInput.Length == 4)
        {
            var userId      = GlobalState.UsuarioActual?.Id ?? 0;
            var pinGuardado = await SecureStorage.Default.GetAsync($"pin_caja_{userId}") ?? "";
            if (pinInput == pinGuardado)
            {
                mostrarPinModal      = false;
                mostrarConfirmCerrar = true;
            }
            else
            {
                errorPin = "PIN incorrecto.";
            }
            pinInput = "";
        }
    }

    private void BorrarPinCierre() { if (pinInput.Length > 0) pinInput = pinInput[..^1]; errorPin = ""; }

    private void AgregarIncidente() => incidentes.Add(new IncidenteDto());

    private async Task CerrarCajaAsync()
    {
        cerrando      = true;
        mensajeCierre = "";
        try
        {
            string nombreEmpresa = "Arkon ONE";
            try { var e = await EmpresaService.ObtenerAsync(); nombreEmpresa = e.Nombre; }
            catch { /* default */ }

            // Re-consultar TODO al momento del cierre (los totales de la pantalla
            // quedaron obsoletos: ventas posteriores a la carga se perderían).
            totalDiario     = await CajaService.ObtenerTotalDiarioAsync(fechaDia);
            totalEfectivo   = await CajaService.ObtenerTotalEfectivoAsync(fechaDia);
            totalTarjeta    = await CajaService.ObtenerTotalTarjetaAsync(fechaDia);
            totalOtros      = totalDiario - totalEfectivo - totalTarjeta;
            if (totalOtros < 0) totalOtros = 0;
            cantidadOrdenes = await CajaService.ObtenerCantidadOrdenesAsync(fechaDia);
            desglose        = await CajaService.ObtenerDesglosePorMetodoPagoAsync(fechaDia);
            ordenesHoy      = await OrdenTrabajoService.ObtenerPorFechaAsync(fechaDia);

            // Productos vendidos: solo ventas reales completadas/entregadas del día
            // (excluye cotizaciones y encargos pendientes que no generaron ingreso).
            var productosVendidos = ordenesHoy
                .Where(o => o.TipoOrden != TipoOrden.Cotizacion
                         && (o.Estado == EstadoOrden.Completado || o.Estado == EstadoOrden.Entregado))
                .SelectMany(o => o.ItemsOrdenTrabajo)
                .GroupBy(i => new {
                    Desc  = i.Descripcion ?? "—",
                    Talla = i.Talla ?? "",
                    Color = i.Color ?? ""
                })
                .Select(g =>
                {
                    var partes = new List<string>();
                    if (!string.IsNullOrEmpty(g.Key.Talla)) partes.Add(g.Key.Talla);
                    if (!string.IsNullOrEmpty(g.Key.Color)) partes.Add(g.Key.Color);
                    return new ProductoVendidoDto
                    {
                        Nombre        = g.Key.Desc,
                        Variante      = string.Join(" / ", partes),
                        CantidadTotal = g.Sum(i => i.Cantidad),
                        TotalVendido  = g.Sum(i => i.SubtotalMonto ?? 0m)
                    };
                })
                .OrderByDescending(p => p.TotalVendido)
                .ToList();

            var reporte = new ReporteDiario
            {
                Fecha                    = fechaDia.ToString("yyyy-MM-dd"),
                NombreEmpresa            = nombreEmpresa,
                TotalDiario              = totalDiario,
                TotalEfectivo            = totalEfectivo,
                TotalTarjeta             = totalTarjeta,
                TotalOtros               = totalOtros,
                DineroEsperadoEnCaja     = totalEfectivo,
                DineroEsperadoNoEfectivo = totalTarjeta + totalOtros,
                CantidadOrdenes          = cantidadOrdenes,
                HoraCierre               = DateTime.Now.ToString("HH:mm:ss"),
                CerradoPor               = GlobalState.UsuarioActual != null
                                           ? $"{GlobalState.UsuarioActual.PrimerNombre} {GlobalState.UsuarioActual.PrimerApellido}"
                                           : "Sistema",
                Observaciones            = observacionesCierre.Trim(),
                Desglose                 = desglose,
                ProductosVendidos        = productosVendidos,
                Incidentes               = incidentes.Where(i => !string.IsNullOrWhiteSpace(i.Descripcion) || i.MontoAfectado != 0).ToList()
            };

            bool firebaseOk = false;
            if (firebaseConfigurado)
                firebaseOk = await FirebaseService.EnviarReporteDiarioAsync(reporte);

            // Marcar el día como cerrado: evita cierres duplicados aunque se
            // navegue fuera y vuelva a la página.
            Preferences.Set($"cierre_caja_{fechaDia:yyyy-MM-dd}", true);
            cajaYaCerrada = true;
            exitoCierre   = true;
            mensajeCierre = firebaseConfigurado
                ? (firebaseOk
                    ? "Caja cerrada. Reporte enviado a Firebase correctamente."
                    : "Caja cerrada. No se pudo enviar a Firebase — verifique conexión.")
                : "Caja cerrada correctamente.";

            await Task.Delay(2000);
            mostrarConfirmCerrar = false;
        }
        catch (Exception ex)
        {
            exitoCierre   = false;
            mensajeCierre = $"Error al cerrar caja: {ex.Message}";
        }
        finally
        {
            cerrando = false;
        }
    }

    private int PorcentajeMetodo(decimal valor)
    {
        if (totalDiario == 0) return 0;
        return (int)Math.Round(valor / totalDiario * 100);
    }

    private async Task AbrirHistorialAsync()
    {
        mostrarHistorial  = true;
        reporteDetalle    = null;
        cargandoHistorial = true;
        fechasConReporte  = await FirebaseService.ListarFechasConReporteAsync(30);
        cargandoHistorial = false;
    }

    private async Task VerReporteAsync(DateTime fecha)
    {
        cargandoHistorial = true;
        reporteDetalle    = await FirebaseService.ObtenerReporteDiarioAsync(fecha);
        cargandoHistorial = false;
    }
}
