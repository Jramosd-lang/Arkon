using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class InventarioServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private InventarioService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new InventarioService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private async Task<int> StockActualAsync()
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        return (await ctx.ExistenciasInventario.FindAsync(_db.ExistenciaId))!.CantidadDisponible;
    }

    [Fact]
    public async Task AjusteEntrando_SumaYRegistraMovimiento()
    {
        await _service.AjustarStockAsync(_db.ExistenciaId, 5, "entrada", _db.UsuarioId, "Compra directa");
        Assert.Equal(15, await StockActualAsync());

        var movimientos = await _service.ObtenerMovimientosAsync(_db.ExistenciaId);
        var entrada = movimientos.Single(m => m.TipoMovimiento == "entrada");
        Assert.Equal(5, entrada.Cantidad);
        Assert.Equal("Compra directa", entrada.Observaciones);
    }

    [Fact]
    public async Task AjusteSalidaConStockSuficiente_Resta()
    {
        await _service.AjustarStockAsync(_db.ExistenciaId, 4, "salida", _db.UsuarioId);
        Assert.Equal(6, await StockActualAsync());
    }

    [Fact]
    public async Task AjusteSalidaMayorQueStock_Lanza()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.AjustarStockAsync(_db.ExistenciaId, 50, "salida", _db.UsuarioId));
        Assert.Equal(10, await StockActualAsync());
    }

    [Theory]
    [InlineData("ajuste")]
    [InlineData("")]
    public async Task AjusteConTipoInvalido_LanzaSinModificarStock(string tipo)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.AjustarStockAsync(_db.ExistenciaId, 1, tipo, _db.UsuarioId));
        Assert.Equal(10, await StockActualAsync());
    }

    [Fact]
    public async Task AjusteEnExistenciaInexistente_Lanza()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.AjustarStockAsync(999999, 1, "entrada", _db.UsuarioId));
    }

    [Fact]
    public async Task ActualizarLimites_Persiste()
    {
        await _service.ActualizarLimitesAsync(_db.ExistenciaId, stockMinimo: 3, stockMaximo: 50);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var existencia = await ctx.ExistenciasInventario.FindAsync(_db.ExistenciaId);
        Assert.Equal(3, existencia!.StockMinimo);
        Assert.Equal(50, existencia.StockMaximo);
    }

    [Fact]
    public async Task ObtenerBajoStock_DetectaStockMinimo()
    {
        await _service.ActualizarLimitesAsync(_db.ExistenciaId, stockMinimo: 15, stockMaximo: null);

        var bajos = await _service.ObtenerBajoStockAsync();
        Assert.Contains(bajos, e => e.Id == _db.ExistenciaId);
    }
}
