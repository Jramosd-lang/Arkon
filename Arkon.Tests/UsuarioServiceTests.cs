using System.Security.Cryptography;
using System.Text;
using Arkon.Tests.Infraestructura;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Servicios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arkon.Tests
{
    public class UsuarioServiceTests : TestBase
    {
        [Fact]
        public async Task Hash_PBKDF2_Roundtrip_AutenticacionValidaEInvalida()
        {
            var servicio = Db.Servicio<UsuarioService>();
            var correo = $"{Guid.NewGuid():N}@prueba.local";

            var creado = await servicio.CrearAsync(new Usuario
            {
                PrimerNombre = "Ana",
                PrimerApellido = "Gómez",
                Correo = correo,
                Telefono = "3001112233",
                RolId = 1,
                Estado = Estado.Activo,
            }, "clave123");

            Assert.StartsWith("pbkdf2$", creado.ContrasenaHash);

            var autenticado = await servicio.AutenticarAsync(correo, "clave123");
            Assert.NotNull(autenticado);
            Assert.Equal(creado.Id, autenticado!.Id);

            Assert.Null(await servicio.AutenticarAsync(correo, "clave incorrecta"));
        }

        [Fact]
        public async Task Hash_Legacy_SHA256_Se_Migra_Al_Login()
        {
            await using var db = Db.CrearContexto();
            var legacyHash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes("antigua"))).ToLower();
            var usuario = new Usuario
            {
                PrimerNombre = "Luis",
                PrimerApellido = "Legacy",
                Correo = $"{Guid.NewGuid():N}@prueba.local",
                Telefono = "3009998877",
                ContrasenaHash = legacyHash,
                RolId = 1,
                Estado = Estado.Activo,
                FechaCreacion = DateTime.Now,
            };
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
            var usuarioId = usuario.Id;

            var servicio = Db.Servicio<UsuarioService>();
            Assert.NotNull(await servicio.AutenticarAsync(usuario.Correo, "antigua"));

            await using var verificacion = Db.CrearContexto();
            var enDb = await verificacion.Usuarios.AsNoTracking().SingleAsync(u => u.Id == usuarioId);
            Assert.StartsWith("pbkdf2$", enDb.ContrasenaHash);

            // El hash migrado (PBKDF2) sigue verificando la misma contraseña.
            Assert.NotNull(await servicio.AutenticarAsync(usuario.Correo, "antigua"));
        }

        [Fact]
        public async Task ActualizarAsync_No_Pisa_ContrasenaHash()
        {
            var servicio = Db.Servicio<UsuarioService>();
            var creado = await servicio.CrearAsync(new Usuario
            {
                PrimerNombre = "Pedro",
                PrimerApellido = "Martínez",
                Correo = $"{Guid.NewGuid():N}@prueba.local",
                Telefono = "3005554433",
                RolId = 1,
                Estado = Estado.Activo,
            }, "clave123");

            var hashOriginal = (await servicio.ObtenerPorIdAsync(creado.Id))!.ContrasenaHash;

            var parcial = new Usuario
            {
                Id = creado.Id,
                PrimerNombre = "NombreCambiado",
                RolId = 1,
                Estado = Estado.Activo,
                ContrasenaHash = string.Empty,
            };
            await servicio.ActualizarAsync(parcial);

            await using var db = Db.CrearContexto();
            var enDb = await db.Usuarios.AsNoTracking().SingleAsync(u => u.Id == creado.Id);
            Assert.Equal(hashOriginal, enDb.ContrasenaHash);
            Assert.Equal("NombreCambiado", enDb.PrimerNombre);
        }

        [Fact]
        public async Task Eliminar_NoPermiteDesactivarAlUltimoAdministradorActivo()
        {
            var servicio = Db.Servicio<UsuarioService>();
            var admin = await servicio.CrearAsync(new Usuario
            {
                PrimerNombre = "Único",
                PrimerApellido = "Admin",
                Correo = $"{Guid.NewGuid():N}@prueba.local",
                Telefono = "3007778899",
                RolId = 1,
                Estado = Estado.Activo,
            }, "clave123");

            var error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.EliminarAsync(admin.Id));

            Assert.Equal("No se puede desactivar al último administrador activo.", error.Message);
            Assert.Equal(Estado.Activo, (await servicio.ObtenerPorIdAsync(admin.Id))!.Estado);
        }

        [Fact]
        public async Task Actualizar_NoPermiteQuitarRolAlUltimoAdministradorActivo()
        {
            var servicio = Db.Servicio<UsuarioService>();
            var admin = await servicio.CrearAsync(new Usuario
            {
                PrimerNombre = "Único",
                PrimerApellido = "Admin",
                Correo = $"{Guid.NewGuid():N}@prueba.local",
                Telefono = "3008889900",
                RolId = 1,
                Estado = Estado.Activo,
            }, "clave123");

            var cambio = new Usuario
            {
                Id = admin.Id,
                PrimerNombre = admin.PrimerNombre,
                PrimerApellido = admin.PrimerApellido,
                Correo = admin.Correo,
                Telefono = admin.Telefono,
                RolId = 2,
                Estado = Estado.Activo,
            };

            var error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => servicio.ActualizarAsync(cambio));

            Assert.Equal("No se puede quitar el último administrador activo.", error.Message);
            Assert.Equal(1, (await servicio.ObtenerPorIdAsync(admin.Id))!.RolId);
        }
    }
}
