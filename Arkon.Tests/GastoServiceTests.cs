using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class GastoServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private GastoService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new GastoService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task CrearInsumo_ValidaNombre()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CrearInsumoAsync("   ", "kilo"));

        var insumo = await _service.CrearInsumoAsync("Hilo poliéster", "metro");
        Assert.Equal("metro", insumo.Unidad);
        Assert.True(insumo.Activo);
    }

    [Fact]
    public async Task RegistrarCompra_CalculaTotal()
    {
        var insumo = await _service.CrearInsumoAsync("Entretela", "metro");

        var compra = await _service.RegistrarCompraAsync(insumo.Id, 3.5m, 4000m);

        Assert.Equal(14000m, compra.Total); // 3.5 m × $4.000
        Assert.Equal(4000m, compra.PrecioUnitario);
    }

    [Fact]
    public async Task RegistrarCompra_ValidaCantidadYPrecio()
    {
        var insumo = await _service.CrearInsumoAsync("Hilo", "unidad");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarCompraAsync(insumo.Id, 0m, 100m));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarCompraAsync(insumo.Id, -5m, 100m));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarCompraAsync(insumo.Id, 1m, -100m));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegistrarCompraAsync(99999, 1m, 100m));
    }

    [Fact]
    public async Task ComprasDelMismoInsumo_ConPreciosDistintos()
    {
        var insumo = await _service.CrearInsumoAsync("Hilo", "unidad");

        // El precio por unidad se toma cada compra (cambió de precio entre días)
        await _service.RegistrarCompraAsync(insumo.Id, 10m, 1000m);
        await _service.RegistrarCompraAsync(insumo.Id, 10m, 1500m);

        var total = await _service.ObtenerTotalGastosAsync(DateTime.Today.AddDays(-1), DateTime.Now);
        Assert.Equal(25000m, total); // 10×1000 + 10×1500
    }

    [Fact]
    public async Task ReportePorInsumo_SumaPorNombre()
    {
        var hilo = await _service.CrearInsumoAsync("Hilo", "unidad");
        var entretela = await _service.CrearInsumoAsync("Entretela", "metro");

        await _service.RegistrarCompraAsync(hilo.Id, 2m, 5000m);
        await _service.RegistrarCompraAsync(hilo.Id, 1m, 5000m);
        await _service.RegistrarCompraAsync(entretela.Id, 3m, 2000m);

        var porInsumo = await _service.ObtenerGastoPorInsumoAsync(DateTime.Today.AddDays(-1), DateTime.Now);

        Assert.Equal(2, porInsumo.Count);
        Assert.Equal(15000m, porInsumo["Hilo"]);
        Assert.Equal(6000m, porInsumo["Entretela"]);
    }

    [Fact]
    public async Task ReporteMensual_Historico12Meses()
    {
        var insumo = await _service.CrearInsumoAsync("Tela", "metro");

        // Compra de este mes y una del mes anterior
        await _service.RegistrarCompraAsync(insumo.Id, 1m, 10000m);
        await using (var ctx = await _db.Factory.CreateDbContextAsync())
        {
            ctx.ComprasInsumos.Add(new CompraInsumo
            {
                InsumoId = insumo.Id,
                Fecha = DateTime.Now.AddMonths(-1),
                Cantidad = 2m,
                PrecioUnitario = 8000m,
                Total = 16000m
            });
            await ctx.SaveChangesAsync();
        }

        var historico = await _service.ObtenerGastoPorMesAsync(12);

        Assert.Equal(2, historico.Count); // dos meses con registros
        var mesActual = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        var mesAnterior = mesActual.AddMonths(-1);
        Assert.Equal(10000m, historico[(mesActual.Year, mesActual.Month)]);
        Assert.Equal(16000m, historico[(mesAnterior.Year, mesAnterior.Month)]);
    }

    [Fact]
    public async Task DesactivarInsumo_ConservaHistorico()
    {
        var insumo = await _service.CrearInsumoAsync("Cierre", "unidad");
        await _service.RegistrarCompraAsync(insumo.Id, 5m, 1000m);

        await _service.DesactivarInsumoAsync(insumo.Id);

        var activos = await _service.ObtenerInsumosAsync();
        Assert.Empty(activos);
        Assert.Equal(5000m, await _service.ObtenerTotalGastosAsync(DateTime.Today.AddDays(-1), DateTime.Now));
    }
}
