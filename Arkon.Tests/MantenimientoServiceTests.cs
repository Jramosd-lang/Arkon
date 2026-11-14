using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class MantenimientoServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private MantenimientoService _service = null!;
    private string _baseDir = "";

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new MantenimientoService(_db.Factory);
        _baseDir = Path.Combine(Path.GetTempPath(), $"arkon_mant_{Guid.NewGuid():N}");
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        if (Directory.Exists(_baseDir)) Directory.Delete(_baseDir, recursive: true);
    }

    private string CrearArchivo(string rutaRelativa, DateTime fechaModificacion)
    {
        var ruta = Path.Combine(_baseDir, rutaRelativa);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllBytes(ruta, new byte[1024]);
        File.SetLastWriteTime(ruta, fechaModificacion);
        return ruta;
    }

    private async Task<int> MarcarProductoConImagenAsync(string url)
    {
        await using var ctx = await _db.Factory.CreateDbContextAsync();
        var producto = new Entidades.Producto
        {
            Nombre = "Con imagen",
            UnidadMedida = "unidad",
            PrecioBase = 10m,
            RequiereInventario = false,
            Estado = Estado.Activo,
            FechaAdicion = DateTime.Now,
            CategoriaId = 1,
            CodigoSku = $"CAT-{Guid.NewGuid():N}"[..10],
            UrlImagen = url
        };
        ctx.Productos.Add(producto);
        await ctx.SaveChangesAsync();
        return producto.Id;
    }

    [Fact]
    public async Task Limpieza_EliminaHuerfanas_ConservaReferenciadas()
    {
        // Referenciada (producto con imagen en BD)
        var referenciada = Path.GetFullPath(CrearArchivo(
            Path.Combine("imagenes", "productos", "referenciada.png"),
            DateTime.Now.AddDays(-5)));
        await MarcarProductoConImagenAsync(referenciada);

        // Huérfanas (viejas)
        CrearArchivo(Path.Combine("imagenes", "productos", "huerfana1.png"), DateTime.Now.AddDays(-5));
        CrearArchivo(Path.Combine("imagenes", "variantes", "huerfana2.png"), DateTime.Now.AddDays(-5));
        CrearArchivo(Path.Combine("bordados", "huerfana3.png"), DateTime.Now.AddDays(-5));

        var (archivos, bytes) = await _service.LimpiarImagenesAsync(_baseDir);

        Assert.Equal(3, archivos);
        Assert.Equal(3 * 1024, bytes);
        Assert.True(File.Exists(referenciada), "la imagen referenciada debe conservarse");
        Assert.False(File.Exists(Path.Combine(_baseDir, "imagenes", "productos", "huerfana1.png")));
        Assert.False(File.Exists(Path.Combine(_baseDir, "bordados", "huerfana3.png")));
    }

    [Fact]
    public async Task Limpieza_NuncaBorraArchivosRecientes()
    {
        // Subida en curso: creada hace un minuto, no referenciada todavía
        var reciente = CrearArchivo(
            Path.Combine("imagenes", "productos", "reciente.png"), DateTime.Now.AddMinutes(-1));

        var (archivos, _) = await _service.LimpiarImagenesAsync(_baseDir);

        Assert.Equal(0, archivos);
        Assert.True(File.Exists(reciente));
    }

    [Fact]
    public async Task Limpieza_SinCarpetas_NoFalla()
    {
        var (archivos, bytes) = await _service.LimpiarImagenesAsync(_baseDir);
        Assert.Equal(0, archivos);
        Assert.Equal(0, bytes);
    }
}
