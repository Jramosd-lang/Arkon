using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests;

public sealed class ProductoServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private ProductoService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new ProductoService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private Producto NuevoProducto(bool requiereInventario = true)
        => new()
        {
            Nombre = "Bordado Test",
            UnidadMedida = "unidad",
            PrecioBase = 5000m,
            CostoEstimado = 2500m,
            RequiereInventario = requiereInventario,
            Estado = Estado.Activo,
            CategoriaId = 1 // seed de TestDb
        };

    [Fact]
    public async Task CrearConVariantes_MatrizTallaColor_CreaVariantesYExistencias()
    {
        var producto = await _service.CrearConVariantesAsync(
            NuevoProducto(),
            new List<string> { "S", "M" },
            new List<string> { "Rojo", "Azul" });

        Assert.StartsWith("CAT-", producto.CodigoSku);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var variantes = await ctx.VariantesProductos
            .Where(v => v.ProductoId == producto.Id)
            .ToListAsync();
        Assert.Equal(4, variantes.Count); // 2 tallas × 2 colores
        Assert.All(variantes, v => Assert.Equal(Estado.Activo, v.Estado));
        Assert.All(variantes, v => Assert.False(string.IsNullOrEmpty(v.CodigoVariante)));

        var existencias = await ctx.ExistenciasInventario
            .Where(e => variantes.Select(v => v.Id).Contains(e.VarianteId))
            .ToListAsync();
        Assert.Equal(4, existencias.Count);
        Assert.All(existencias, e => Assert.Equal(0, e.CantidadDisponible));
        Assert.All(existencias, e => Assert.Equal(_db.UbicacionId, e.UbicacionId));
    }

    [Fact]
    public async Task CrearSinVariantes_RechazaProductoSinVarianteValida()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CrearConVariantesAsync(NuevoProducto(), new(), new()));
    }

    [Fact]
    public async Task EliminarProducto_DejaInactivo()
    {
        var producto = await _service.CrearConVariantesAsync(
            NuevoProducto(), new List<string> { "No aplica" }, new List<string> { "Único" });

        await _service.EliminarAsync(producto.Id);

        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var estado = await ctx.Productos
            .Where(p => p.Id == producto.Id)
            .Select(p => p.Estado)
            .FirstAsync();
        Assert.Equal(Estado.Inactivo, estado);
    }
}
