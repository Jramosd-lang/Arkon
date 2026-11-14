using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests;

public sealed class ProveedorServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private OrdenCompraService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new OrdenCompraService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private Proveedor NuevoProveedor(string nombre = "Carlos")
        => new()
        {
            PrimerNombre = nombre,
            PrimerApellido = "Martínez",
            Correo = $"{nombre.ToLower()}@proveedor.com",
            Telefono = "3001112233",
            Estado = Estado.Activo
        };

    private ProveedorProducto Catalogo(int varianteId, decimal? precio = null)
        => new() { VarianteProductoId = varianteId, PrecioAcordado = precio };

    [Fact]
    public async Task GuardarProveedor_SinProductos_Lanza()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GuardarProveedorAsync(NuevoProveedor(), Array.Empty<ProveedorProducto>()));
    }

    [Fact]
    public async Task GuardarProveedor_ConProductos_CreaCodigoYCatalogo()
    {
        var proveedor = await _service.GuardarProveedorAsync(
            NuevoProveedor(),
            new[] { Catalogo(_db.VarianteId, 8000m) });

        Assert.StartsWith("PRV-", proveedor.Codigo);

        var catalogo = await _service.ObtenerProductosProveedorAsync(proveedor.Id);
        var fila = Assert.Single(catalogo);
        Assert.Equal(_db.VarianteId, fila.VarianteProductoId);
        Assert.Equal(8000m, fila.PrecioAcordado);
        Assert.Equal("Camiseta Test", fila.Variante?.Producto?.Nombre);
    }

    [Fact]
    public async Task GuardarProveedor_DuplicadoEnCatalogo_Lanza()
    {
        var proveedor = await _service.GuardarProveedorAsync(
            NuevoProveedor(), new[] { Catalogo(_db.VarianteId) });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GuardarProveedorAsync(
                new Proveedor { Id = proveedor.Id, PrimerNombre = "X", PrimerApellido = "Y", Correo = "x@x.com", Telefono = "1", Estado = Estado.Activo },
                new[] { Catalogo(_db.VarianteId), Catalogo(_db.VarianteId) }));
    }

    [Fact]
    public async Task EditarProveedor_SincronizaCatalogo()
    {
        var proveedor = await _service.GuardarProveedorAsync(
            NuevoProveedor(), new[] { Catalogo(_db.VarianteId, 5000m) });

        // Editar: cambia el precio y "elimina" el único producto agregando otro distinto
        // (usamos la misma variante + una inexistente no permitido por FK; por eso
        // probamos el cambio de precio y luego quitar todo → lanza en la próxima edición)
        await _service.GuardarProveedorAsync(
            new Proveedor
            {
                Id = proveedor.Id,
                PrimerNombre = "Carlos",
                PrimerApellido = "Martínez",
                Correo = "carlos@proveedor.com",
                Telefono = "3001112233",
                Estado = Estado.Activo
            },
            new[] { Catalogo(_db.VarianteId, 9500m) });

        var catalogo = await _service.ObtenerProductosProveedorAsync(proveedor.Id);
        var fila = Assert.Single(catalogo);
        Assert.Equal(9500m, fila.PrecioAcordado);
    }

    [Fact]
    public async Task EditarProveedor_QuitarTodosLosProductos_Lanza()
    {
        var proveedor = await _service.GuardarProveedorAsync(
            NuevoProveedor(), new[] { Catalogo(_db.VarianteId) });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GuardarProveedorAsync(
                new Proveedor
                {
                    Id = proveedor.Id,
                    PrimerNombre = "Carlos",
                    PrimerApellido = "Martínez",
                    Correo = "carlos@proveedor.com",
                    Telefono = "3001112233",
                    Estado = Estado.Activo
                },
                Array.Empty<ProveedorProducto>()));
    }

    [Fact]
    public async Task DesactivarProveedor_NoSeBorra_QuedaInactivo()
    {
        var proveedor = await _service.GuardarProveedorAsync(
            NuevoProveedor(), new[] { Catalogo(_db.VarianteId) });

        await _service.DesactivarProveedorAsync(proveedor.Id, activar: false);

        var proveedores = await _service.ObtenerProveedoresAsync();
        var obtenido = proveedores.Single(p => p.Id == proveedor.Id);
        Assert.Equal(Estado.Inactivo, obtenido.Estado);
        // el catálogo se conserva
        Assert.NotEmpty(await _service.ObtenerProductosProveedorAsync(proveedor.Id));
    }

    [Fact]
    public async Task CrearOC_SinProveedorValido_NoDebeSerPosible()
    {
        // La validación de negocio: la OC requiere ProveedorId (FK obligatoria).
        // Sin proveedor real, la FK de SQLite debe rechazar el guardado.
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var orden = new OrdenCompra
        {
            Estado = "pendiente",
            ProveedorId = 99999, // inexistente
            UbicacionDestinoId = _db.UbicacionId,
            UsuarioId = _db.UsuarioId,
            TotalMonto = 100m
        };
        ctx.OrdenesCompra.Add(orden);
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }
}
