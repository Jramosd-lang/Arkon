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
    private const int MaxIntentosPin = 5;

    // ─── Cierre extra ───
    private string observacionesCierre = "";
    private List<IncidenteDto> incidentes = new();

    // ─── Historial de reportes (BD local) ───
    private bool mostrarHistorial   = false;
    private bool cargandoHistorial  = false;
    private List<DateTime> fechasConReporte = new();
    private ReporteDiario? reporteDetalle;

    protected override async Task OnInitializedAsync()
    {
        firebaseConfigurado = await FirebaseService.EstaConfiguradoAsync();
        fechaDia = DateTime.Today;
        await CargarTotalesAsync();
        // La fuente de verdad del cierre diario es la base de datos local
        var reporteHoy = await ReporteService.ObtenerPorFechaAsync(fechaDia);
        cajaYaCerrada = reporteHoy is not null;
        cargando        = false;
    }

    // Un solo query GROUP BY: total, efectivo, tarjeta, otros, desglose y #órdenes
    private async Task CargarTotalesAsync()
    {
        var resumen = await CajaService.ObtenerResumenDiaAsync(fechaDia);
        totalDiario     = resumen.TotalDiario;
        totalEfectivo   = resumen.TotalEfectivo;
        totalTarjeta    = resumen.TotalTarjeta;
        totalOtros      = resumen.TotalOtros;
        if (totalOtros < 0) totalOtros = 0;
        cantidadOrdenes = resumen.CantidadOrdenes;
        desglose        = resumen.Desglose;
        ordenesHoy      = await OrdenTrabajoService.ObtenerConPagosEnFechaAsync(fechaDia);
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
            if (await EstaPinBloqueadoAsync(userId))
            {
                errorPin = "El PIN está bloqueado. Usa «Olvidé mi PIN» para solicitar un restablecimiento supervisado.";
                pinInput = "";
                return;
            }
            var pinGuardado = await SecureStorage.Default.GetAsync($"pin_caja_{userId}") ?? "";
            if (pinInput == pinGuardado)
            {
                await LimpiarIntentosPinAsync(userId);
                mostrarPinModal      = false;
                mostrarConfirmCerrar = true;
            }
            else
            {
                var intentos = await RegistrarIntentoFallidoPinAsync(userId);
                errorPin = intentos >= MaxIntentosPin
                    ? "PIN bloqueado tras 5 intentos. Solicita un restablecimiento supervisado."
                    : $"PIN incorrecto. Te quedan {MaxIntentosPin - intentos} intento(s).";
            }
            pinInput = "";
        }
    }

    private void BorrarPinCierre() { if (pinInput.Length > 0) pinInput = pinInput[..^1]; errorPin = ""; }

    private void IrARecuperarPin()
    {
        mostrarPinModal = false;
        pinInput = "";
        errorPin = "";
        NavigationManager.NavigateTo("/pin-setup?recuperar=true");
    }

    private static async Task<bool> EstaPinBloqueadoAsync(int usuarioId)
        => (await SecureStorage.Default.GetAsync($"pin_caja_bloqueado_{usuarioId}") ?? "") == "1";

    private static async Task<int> RegistrarIntentoFallidoPinAsync(int usuarioId)
    {
        var texto = await SecureStorage.Default.GetAsync($"pin_caja_intentos_{usuarioId}");
        _ = int.TryParse(texto, out var intentos);
        intentos++;
        await SecureStorage.Default.SetAsync($"pin_caja_intentos_{usuarioId}", intentos.ToString());
        if (intentos >= MaxIntentosPin)
            await SecureStorage.Default.SetAsync($"pin_caja_bloqueado_{usuarioId}", "1");
        return intentos;
    }

    private static Task LimpiarIntentosPinAsync(int usuarioId)
    {
        SecureStorage.Default.Remove($"pin_caja_intentos_{usuarioId}");
        SecureStorage.Default.Remove($"pin_caja_bloqueado_{usuarioId}");
        return Task.CompletedTask;
    }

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
            await CargarTotalesAsync();
            ordenesHoy = await OrdenTrabajoService.ObtenerConPagosEnFechaAsync(fechaDia);

            // Productos/cargos asociados a los cobros del día. Se usa la fecha de
            // pago (no la de creación), así un encargo cobrado hoy sí aparece aunque
            // se haya creado antes.
            var productosVendidos = ordenesHoy
                .Where(o => o.TipoOrden != TipoOrden.Cotizacion)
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

            // El reporte SIEMPRE queda primero en la base de datos local (fuente de
            // verdad). Firebase es solo una copia opcional y no debe bloquear el cierre.
            await ReporteService.GuardarAsync(reporte);

            bool firebaseOk = false;
            if (firebaseConfigurado)
                firebaseOk = await FirebaseService.EnviarReporteDiarioAsync(reporte);

            // El día queda marcado como cerrado en la base de datos (reportes_diarios)
            cajaYaCerrada = true;
            exitoCierre   = true;
            mensajeCierre = firebaseConfigurado
                ? (firebaseOk
                    ? "Caja cerrada. Reporte guardado en la base de datos y enviado a Firebase."
                    : "Caja cerrada. Reporte guardado en la base de datos (Firebase no disponible).")
                : "Caja cerrada. Reporte guardado en la base de datos.";

            await Task.Delay(2000);
            mostrarConfirmCerrar = false;
        }
        catch (Exception)
        {
            exitoCierre   = false;
            mensajeCierre = "No se pudo cerrar la caja. Inténtalo de nuevo.";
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
        try
        {
            // Historial desde la base de datos local (sin red)
            fechasConReporte = await ReporteService.ObtenerFechasConReporteAsync(30);
        }
        catch
        {
            fechasConReporte = new();
            Notificacion.MostrarError("No se pudo consultar el historial de reportes.");
        }
        finally
        {
            cargandoHistorial = false;
        }
    }

    private async Task VerReporteAsync(DateTime fecha)
    {
        cargandoHistorial = true;
        try
        {
            reporteDetalle = await ReporteService.ObtenerPorFechaAsync(fecha);
        }
        catch
        {
            reporteDetalle = null;
            Notificacion.MostrarError("No se pudo cargar el reporte del día.");
        }
        finally
        {
            cargandoHistorial = false;
        }
    }
}
