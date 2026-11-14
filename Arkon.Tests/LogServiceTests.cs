using Entidades;
using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class LogServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private LogService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new LogService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task Registrar_PersisteYListaRecientes()
    {
        await _service.RegistrarAsync("Configuración", "Datos de la empresa actualizados", "Arkon ONE", _db.UsuarioId);
        await _service.RegistrarAsync("Usuarios", "Nuevo usuario registrado");

        var eventos = await _service.ObtenerRecientesAsync(10);

        Assert.True(eventos.Count >= 2);
        Assert.Contains(eventos, e => e.Categoria == "Configuración" && e.Mensaje.Contains("empresa"));
        Assert.Contains(eventos, e => e.Categoria == "Usuarios");
        var conUsuario = eventos.First(e => e.UsuarioId == _db.UsuarioId);
        Assert.True(conUsuario.FechaHora <= DateTime.Now);
    }

    [Fact]
    public async Task Registrar_MensajeLargo_SeTrunca()
    {
        var mensajeLargo = new string('x', 900);
        await _service.RegistrarAsync("Test", mensajeLargo);

        var eventos = await _service.ObtenerRecientesAsync(5);
        var evento = eventos.First(e => e.Categoria == "Test");
        Assert.True(evento.Mensaje.Length <= 500);
    }

    [Fact]
    public async Task Registrar_CategoriaLarga_NoFalla()
    {
        // categoría >30 chars se trunca sin lanzar (el log nunca rompe el negocio)
        await _service.RegistrarAsync(new string('y', 60), "mensaje");
        var eventos = await _service.ObtenerRecientesAsync(5);
        Assert.Contains(eventos, e => e.Categoria.Length <= 30);
    }
}
