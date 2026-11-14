using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace LogicaNegocio.Servicios
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public UsuarioService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<Usuario>> ObtenerTodosAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .OrderBy(u => u.PrimerApellido)
                .ThenBy(u => u.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Usuario?> ObtenerPorIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .Include(u => u.UbicacionAsignada)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<Usuario?> AutenticarAsync(string correo, string contrasena)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var usuario = await context.Usuarios
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Correo == correo && u.Estado == Estado.Activo);

            if (usuario is null || !VerificarContrasena(contrasena, usuario.ContrasenaHash))
                return null;

            // Upgrade transparente: hashes legacy SHA256 se reemplazan por PBKDF2 al iniciar sesión
            if (!usuario.ContrasenaHash.StartsWith(HashPrefix, StringComparison.Ordinal))
                usuario.ContrasenaHash = HashContrasena(contrasena);

            usuario.UltimoAcceso = DateTime.Now;
            await context.SaveChangesAsync();

            return usuario;
        }

        public async Task<Usuario> CrearAsync(Usuario usuario, string contrasena)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            usuario.ContrasenaHash = HashContrasena(contrasena);
            usuario.FechaCreacion = DateTime.Now;
            context.Usuarios.Add(usuario);
            await context.SaveChangesAsync();
            return usuario;
        }

        public async Task<Usuario> ActualizarAsync(Usuario usuario)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var existente = await context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuario.Id);
            if (existente is null)
            {
                context.Usuarios.Add(usuario);
                await context.SaveChangesAsync();
                return usuario;
            }

            // Evita dejar la aplicación sin ningún administrador activo.
            if (existente.RolId == 1 && existente.Estado == Estado.Activo
                && (usuario.RolId != 1 || usuario.Estado != Estado.Activo))
            {
                var otrosAdmins = await context.Usuarios.CountAsync(
                    u => u.Id != usuario.Id && u.RolId == 1 && u.Estado == Estado.Activo);
                if (otrosAdmins == 0)
                    throw new InvalidOperationException("No se puede quitar el último administrador activo.");
            }

            // Copia solo los campos editables: nunca pisa ContrasenaHash ni FechaCreacion
            existente.PrimerNombre = usuario.PrimerNombre;
            existente.PrimerApellido = usuario.PrimerApellido;
            existente.Correo = usuario.Correo;
            existente.Telefono = usuario.Telefono;
            existente.RolId = usuario.RolId;
            existente.Estado = usuario.Estado;
            existente.UbicacionAsignadaId = usuario.UbicacionAsignadaId;
            await context.SaveChangesAsync();
            return existente;
        }

        public async Task CambiarContrasenaAsync(int id, string nuevaContrasena)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var usuario = await context.Usuarios.FindAsync(id);
            if (usuario is null) return;
            usuario.ContrasenaHash = HashContrasena(nuevaContrasena);
            await context.SaveChangesAsync();
        }

        public async Task EliminarAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var usuario = await context.Usuarios.FindAsync(id);
            if (usuario is null) return;

            if (usuario.RolId == 1 && usuario.Estado == Estado.Activo)
            {
                var otrosAdmins = await context.Usuarios.CountAsync(
                    u => u.Id != id && u.RolId == 1 && u.Estado == Estado.Activo);
                if (otrosAdmins == 0)
                    throw new InvalidOperationException("No se puede desactivar al último administrador activo.");
            }

            usuario.Estado = Estado.Inactivo;
            await context.SaveChangesAsync();
        }

        private const string HashPrefix = "pbkdf2";
        private const int IteracionesPbkdf2 = 100_000;

        private static string HashContrasena(string contrasena)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(contrasena, salt, IteracionesPbkdf2, HashAlgorithmName.SHA256, 32);
            return $"{HashPrefix}${IteracionesPbkdf2}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        private static bool VerificarContrasena(string contrasena, string hashAlmacenado)
        {
            var partes = hashAlmacenado.Split('$');
            if (partes.Length == 4 && partes[0] == HashPrefix
                && int.TryParse(partes[1], out var iteraciones) && iteraciones > 0)
            {
                var hashEsperado = Convert.FromBase64String(partes[3]);
                var hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                    contrasena, Convert.FromBase64String(partes[2]), iteraciones, HashAlgorithmName.SHA256, hashEsperado.Length);
                return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
            }

            // Legacy: SHA256 hex sin salt (se migra a PBKDF2 en el próximo login)
            var legacy = SHA256.HashData(Encoding.UTF8.GetBytes(contrasena));
            var legacyHex = Convert.ToHexString(legacy).ToLower();
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(legacyHex), Encoding.UTF8.GetBytes(hashAlmacenado));
        }
    }
}
