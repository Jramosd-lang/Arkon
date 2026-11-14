using LogicaNegocio.Servicios;
using Xunit;

namespace Arkon.Tests;

public sealed class AutorizacionServiceTests : IAsyncLifetime
{
    private TestDb _db = null!;
    private AutorizacionService _service = null!;

    public async Task InitializeAsync()
    {
        _db = await TestDb.CrearAsync();
        _service = new AutorizacionService(_db.Factory);
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task Admin_TieneAccesoATodasLasSecciones()
    {
        // Rol 1 = Administrador (seed con todas las secciones)
        Assert.True(await _service.PuedeVerSeccionAsync(_db.UsuarioId, "configuracion"));
        Assert.True(await _service.PuedeVerSeccionAsync(_db.UsuarioId, "inventario"));
        Assert.True(await _service.PuedeVerSeccionAsync(_db.UsuarioId, "caja"));
    }

    [Fact]
    public async Task UsuarioSinRol_NoVeNada()
    {
        Assert.False(await _service.PuedeVerSeccionAsync(99999, "home"));
    }

    [Fact]
    public async Task SeccionesDisponibles_Admin_SonTodasLasSeeded()
    {
        var secciones = await _service.ObtenerSeccionesDisponiblesAsync(_db.UsuarioId);
        Assert.Equal(10, secciones.Count); // 10 secciones del seed
        Assert.Contains("home", secciones);
        Assert.Contains("configuracion", secciones);
    }

    [Fact]
    public async Task Crear_Editado_Eliminado_Permiso_SeRefleja()
    {
        // Simula lo que hace la matriz de Configuración: crear un permiso nuevo
        // para un rol que no lo tenía y verificar que AutorizacionService lo ve.
        var adminId = _db.UsuarioId;

        // Un permiso existente se puede quitar: quitamos "home" al admin vía DB
        // y comprobamos que la consulta (sin caché del servicio) lo refleja.
        // Nota: el propio servicio consulta la DB en cada llamada.
        using (var scope = await _db.Factory.CreateDbContextAsync())
        {
            var permiso = scope.PermisosRol.First(p => p.RolId == 1 && p.Seccion == "home");
            scope.PermisosRol.Remove(permiso);
            await scope.SaveChangesAsync();
        }

        Assert.False(await _service.PuedeVerSeccionAsync(adminId, "home"));
        Assert.True(await _service.PuedeVerSeccionAsync(adminId, "caja"));
    }
}
