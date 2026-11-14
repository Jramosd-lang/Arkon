using Arkon_ONE.Services;
using Entidades;
using LogicaNegocio.Constantes;
using Microsoft.AspNetCore.Components;

namespace Arkon_ONE.Components.Pages;

public partial class Compras
{
    // ─── Insumos y gastos (módulo único de compras) ───
    private List<Insumo> insumos = new();
    private List<CompraInsumo> comprasInsumos = new();
    private decimal gastoTotalPeriodo;
    private string gastoRango = "mes";
    private Dictionary<string, decimal> gastoPorInsumo = new();

    private bool creandoInsumo = false;
    private int compraInsumoId = 0;
    private string nuevoInsumoNombre = "";
    private string nuevoInsumoUnidad = "unidad";
    private decimal compraCantidad = 1;
    private decimal compraPrecioUnit = 0;
    private string compraObs = "";
    private bool guardandoCompra = false;
    private string mensajeGastos = "";
    private bool cargando = true;

    private int editInsumoId = 0;
    private string editInsumoNombre = "";
    private string editInsumoUnidad = "";

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await CargarGastosAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudieron cargar los insumos y gastos.");
        }
        finally
        {
            cargando = false;
        }
    }

    private (DateTime Desde, DateTime Hasta) RangoGasto() => gastoRango switch
    {
        "semana" => (DateTime.Today.AddDays(-6), DateTime.Now),
        "mes"    => (new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1), DateTime.Now),
        _        => (new DateTime(DateTime.Now.Year, 1, 1), DateTime.Now)
    };

    private async Task CargarGastosAsync()
    {
        var (desde, hasta) = RangoGasto();
        insumos = await GastoService.ObtenerInsumosAsync(incluirInactivos: false);
        comprasInsumos = await GastoService.ObtenerComprasAsync(desde, hasta);
        gastoTotalPeriodo = await GastoService.ObtenerTotalGastosAsync(desde, hasta);
        gastoPorInsumo = await GastoService.ObtenerGastoPorInsumoAsync(desde, hasta);
    }

    private Task CambiarGastoRango(string r)
    {
        gastoRango = r;
        return CargarGastosAsync();
    }

    private string GastoRangoTexto => gastoRango switch
    {
        "semana" => "Últimos 7 días",
        "mes"    => "Mes actual",
        _        => "Año actual"
    };

    private decimal TotalCompraForm => Math.Round(compraCantidad * compraPrecioUnit, 2, MidpointRounding.AwayFromZero);

    private async Task RegistrarCompraAsync()
    {
        if (guardandoCompra) return;
        mensajeGastos = "";
        try
        {
            int insumoId;
            if (creandoInsumo)
            {
                if (string.IsNullOrWhiteSpace(nuevoInsumoNombre))
                {
                    mensajeGastos = "Escribe el nombre del nuevo insumo.";
                    return;
                }
                var creado = await GastoService.CrearInsumoAsync(nuevoInsumoNombre, nuevoInsumoUnidad);
                insumoId = creado.Id;
            }
            else
            {
                insumoId = compraInsumoId;
                if (insumoId == 0)
                {
                    mensajeGastos = "Selecciona un insumo (o crea uno nuevo).";
                    return;
                }
            }

            await GastoService.RegistrarCompraAsync(insumoId, compraCantidad, compraPrecioUnit, compraObs);
            Notificacion.MostrarExito("Compra registrada.");
            compraCantidad = 1;
            compraPrecioUnit = 0;
            compraObs = "";
            await CargarGastosAsync();
        }
        catch (InvalidOperationException ex)
        {
            mensajeGastos = ex.Message;
        }
        catch
        {
            mensajeGastos = "No se pudo registrar la compra.";
            Notificacion.MostrarError(mensajeGastos);
        }
        finally
        {
            guardandoCompra = false;
        }
    }

    private async Task EliminarCompraAsync(CompraInsumo compra)
    {
        var ok = await Confirmacion.Confirmar("¿Eliminar compra?",
            $"Se eliminará el registro de {compra.Insumo?.Nombre} por {Moneda.Monto(compra.Total)}.", "Eliminar");
        if (!ok) return;
        try
        {
            await GastoService.EliminarCompraAsync(compra.Id);
            Notificacion.MostrarExito("Compra eliminada.");
            await CargarGastosAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo eliminar la compra.");
        }
    }

    private void IniciarEditarInsumo(Insumo i)
    {
        editInsumoId = i.Id;
        editInsumoNombre = i.Nombre;
        editInsumoUnidad = i.Unidad;
    }

    private async Task GuardarEditarInsumoAsync()
    {
        if (editInsumoId == 0) return;
        try
        {
            await GastoService.ActualizarInsumoAsync(editInsumoId, editInsumoNombre, editInsumoUnidad);
            editInsumoId = 0;
            Notificacion.MostrarExito("Insumo actualizado.");
            await CargarGastosAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo actualizar el insumo.");
        }
    }

    private async Task DesactivarInsumoAsync(Insumo i)
    {
        var ok = await Confirmacion.Confirmar("¿Desactivar insumo?",
            $"{i.Nombre} dejará de aparecer para nuevas compras. Su histórico se conserva.", "Desactivar");
        if (!ok) return;
        try
        {
            await GastoService.DesactivarInsumoAsync(i.Id);
            Notificacion.MostrarExito("Insumo desactivado.");
            await CargarGastosAsync();
        }
        catch
        {
            Notificacion.MostrarError("No se pudo desactivar el insumo.");
        }
    }

    private decimal PctGastoInsumo(decimal total)
        => gastoTotalPeriodo <= 0 ? 0 : (int)Math.Round(total / gastoTotalPeriodo * 100);

    private async Task ExportarGastosCsvAsync()
    {
        try
        {
            var (desde, hasta) = RangoGasto();
            var compras = await GastoService.ObtenerComprasAsync(desde, hasta);
            var filas = compras.Select(c => new[]
            {
                CsvExporter.Fecha(c.Fecha),
                c.Insumo?.Nombre ?? "",
                c.Insumo?.Unidad ?? "",
                CsvExporter.Num(c.Cantidad),
                CsvExporter.Num(c.PrecioUnitario),
                CsvExporter.Num(c.Total),
                c.Observaciones ?? ""
            });
            var contenido = CsvExporter.ConstruirCsv(
                new[] { "Fecha", "Insumo", "Unidad", "Cantidad", "PrecioUnitario", "Total", "Observaciones" }, filas);
            var ruta = await Archivos.GuardarCsvAsync("gastos", contenido);
            if (ruta is null) { Notificacion.MostrarInfo("Exportación cancelada."); return; }
            Notificacion.MostrarExito($"CSV guardado: {Path.GetFileName(ruta)}");
        }
        catch
        {
            Notificacion.MostrarError("No se pudo exportar el CSV de gastos.");
        }
    }
}
