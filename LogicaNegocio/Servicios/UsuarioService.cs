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
        private readonly SistemaGestionContext _context;

        public UsuarioService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<List<Usuario>> ObtenerTodosAsync()
        {
            return await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .OrderBy(u => u.PrimerApellido)
                .ThenBy(u => u.PrimerNombre)
                .ToListAsync();
        }

        public async Task<Usuario?> ObtenerPorIdAsync(int id)
        {
            return await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .Include(u => u.UbicacionAsignada)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<Usuario?> AutenticarAsync(string correo, string contrasena)
        {
            var hash = HashContrasena(contrasena);
            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Correo == correo && u.ContrasenaHash == hash && u.Estado == Estado.Activo);

            if (usuario is not null)
            {
                usuario.UltimoAcceso = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return usuario;
        }

        public async Task<Usuario> CrearAsync(Usuario usuario, string contrasena)
        {
            usuario.ContrasenaHash = HashContrasena(contrasena);
            usuario.FechaCreacion = DateTime.UtcNow;
            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
            return usuario;
        }

        public async Task<Usuario> ActualizarAsync(Usuario usuario)
        {
            var tracked = _context.ChangeTracker.Entries<Usuario>()
                .FirstOrDefault(e => e.Entity.Id == usuario.Id);
            if (tracked != null) tracked.State = EntityState.Detached;

            _context.Usuarios.Update(usuario);
            await _context.SaveChangesAsync();
            return usuario;
        }

        public async Task CambiarContrasenaAsync(int id, string nuevaContrasena)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario is null) return;
            usuario.ContrasenaHash = HashContrasena(nuevaContrasena);
            await _context.SaveChangesAsync();
        }

        public async Task EliminarAsync(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario is null) return;
            usuario.Estado = Estado.Inactivo;
            await _context.SaveChangesAsync();
        }

        private static string HashContrasena(string contrasena)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(contrasena));
            return Convert.ToHexString(bytes).ToLower();
        }
    }
}
