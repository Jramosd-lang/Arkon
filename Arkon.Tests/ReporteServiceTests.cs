using LogicaNegocio.Constantes;
using LogicaNegocio.DTOs;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests;

public sealed class ReporteServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private ReporteService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new ReporteService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private ReporteDiario NuevoReporte(DateTime fecha, decimal total = 150m)
        => new()
        {
            Fecha = fecha.ToString("yyyy-MM-dd"),
            NombreEmpresa = "Arkon Test",
            SaldoApertura = 100m,
            TotalDiario = total,
            TotalEfectivo = 100m,
            TotalTarjeta = 50m,
            TotalOtros = 0m,
            DineroEsperadoEnCaja = 100m,
            DineroEsperadoNoEfectivo = 50m,
            CantidadOrdenes = 3,
            HoraCierre = "18:30:00",
            CerradoPor = "Cajero Test",
            Observaciones = "Cierre sin novedades",
            Desglose = new Dictionary<string, decimal>
            {
                [MetodoPago.Efectivo] = 100m,
                [MetodoPago.Tarjeta] = 50m
            },
            ProductosVendidos = new List<ProductoVendidoDto>
            {
                new() { Nombre = "Camiseta", Variante = "M / Rojo", CantidadTotal = 4, TotalVendido = 120m }
            },
            Incidentes = new List<IncidenteDto>
            {
                new() { Tipo = "faltante", Descripcion = "Faltan $2 en efectivo", MontoAfectado = -2m }
            }
        };

    [Fact]
    public async Task GuardarYLeer_RoundtripCompleto()
    {
        var fecha = DateTime.Today;
        await _service.GuardarAsync(NuevoReporte(fecha));

        var leido = await _service.ObtenerPorFechaAsync(fecha);

        Assert.NotNull(leido);
        Assert.Equal("Arkon Test", leido!.NombreEmpresa);
        Assert.Equal(150m, leido.TotalDiario);
        Assert.Equal(100m, leido.TotalEfectivo);
        Assert.Equal(3, leido.CantidadOrdenes);
        Assert.Equal("Cajero Test", leido.CerradoPor);
        // JSON serializado/deserializado
        Assert.Equal(100m, leido.Desglose[MetodoPago.Efectivo]);
        Assert.Single(leido.ProductosVendidos);
        Assert.Equal("Camiseta", leido.ProductosVendidos[0].Nombre);
        Assert.Single(leido.Incidentes);
        Assert.Equal(-2m, leido.Incidentes[0].MontoAfectado);
    }

    [Fact]
    public async Task GuardarDosVecesMismoDia_HaceUpsert()
    {
        var fecha = DateTime.Today;
        await _service.GuardarAsync(NuevoReporte(fecha, total: 150m));
        await _service.GuardarAsync(NuevoReporte(fecha, total: 300m));

        var leido = await _service.ObtenerPorFechaAsync(fecha);
        Assert.Equal(300m, leido!.TotalDiario); // el último cierre es el válido

        // y existe exactamente un registro para esa fecha
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var filas = await ctx.ReportesDiarios.CountAsync(r => r.Fecha == fecha.ToString("yyyy-MM-dd"));
        Assert.Equal(1, filas);
    }

    [Fact]
    public async Task FechasConReporte_OrdenDescendente()
    {
        await _service.GuardarAsync(NuevoReporte(DateTime.Today.AddDays(-2)));
        await _service.GuardarAsync(NuevoReporte(DateTime.Today));
        await _service.GuardarAsync(NuevoReporte(DateTime.Today.AddDays(-1)));

        var fechas = await _service.ObtenerFechasConReporteAsync(30);

        Assert.Equal(3, fechas.Count);
        Assert.Equal(DateTime.Today, fechas[0]);
        Assert.Equal(DateTime.Today.AddDays(-2), fechas[2]);
    }

    [Fact]
    public async Task FechasConReporte_RespetaVentanaDeDias()
    {
        await _service.GuardarAsync(NuevoReporte(DateTime.Today));
        await _service.GuardarAsync(NuevoReporte(DateTime.Today.AddDays(-5)));

        var fechas = await _service.ObtenerFechasConReporteAsync(dias: 3);

        Assert.Single(fechas); // la de hace 5 días queda fuera de la ventana
        Assert.Equal(DateTime.Today, fechas[0]);
    }

    [Fact]
    public async Task FechaSinCierre_DevuelveNull()
    {
        var leido = await _service.ObtenerPorFechaAsync(DateTime.Today.AddDays(-1));
        Assert.Null(leido);
    }
}
