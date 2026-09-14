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
            var hash = HashContrasena(contrasena);
            var usuario = await context.Usuarios
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Correo == correo && u.ContrasenaHash == hash && u.Estado == Estado.Activo);

            if (usuario is not null)
            {
                usuario.UltimoAcceso = DateTime.Now;
                await context.SaveChangesAsync();
            }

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
            context.Usuarios.Update(usuario);
            await context.SaveChangesAsync();
            return usuario;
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
            usuario.Estado = Estado.Inactivo;
            await context.SaveChangesAsync();
        }

        private static string HashContrasena(string contrasena)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(contrasena));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}
