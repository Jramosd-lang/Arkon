using Entidades;
using LogicaNegocio.Servicios;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Arkon.Tests;

public sealed class EmpresaServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private EmpresaService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new EmpresaService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task ObtenerSinConfig_CreaRegistroPorDefecto()
    {
        var config = await _service.ObtenerAsync();
        Assert.Equal(19m, config.IvaPorcentaje); // IVA Colombia por defecto
        Assert.False(string.IsNullOrEmpty(config.Nombre));
    }

    [Fact]
    public async Task Guardar_PersisteCambios()
    {
        await _service.ObtenerAsync(); // garantiza registro existente
        var config = await _service.ObtenerAsync();
        config.Nit = "900.123.456-7";
        config.IvaPorcentaje = 5m;
        config.SimboloMoneda = "USD";
        await _service.GuardarAsync(config);

        var releida = await _service.ObtenerAsync();
        Assert.Equal("900.123.456-7", releida.Nit);
        Assert.Equal(5m, releida.IvaPorcentaje);
        Assert.Equal("USD", releida.SimboloMoneda);
    }

    [Fact]
    public async Task VerificarBackup_ValidaSqliteConTablasPrincipales()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"arkon_backup_test_{Guid.NewGuid():N}.db");
        try
        {
            await using (var conexion = new SqliteConnection($"Data Source={ruta}"))
            {
                await conexion.OpenAsync();
                await using var cmd = conexion.CreateCommand();
                cmd.CommandText = "CREATE TABLE clientes(id INTEGER); CREATE TABLE productos(id INTEGER); CREATE TABLE ordenes_trabajo(id INTEGER);";
                await cmd.ExecuteNonQueryAsync();
            }

            var resultado = await _service.VerificarBackupAsync(ruta);
            Assert.True(resultado.EsValido, resultado.Mensaje);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(ruta)) File.Delete(ruta);
        }
    }
}
