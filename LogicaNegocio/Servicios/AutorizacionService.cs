using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class AutorizacionService : IAutorizacionService
    {
        private readonly SistemaGestionContext _context;

        public AutorizacionService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<bool> PuedeVerSeccionAsync(int usuarioId, string seccion)
            => await TienePermisoAsync(usuarioId, seccion, p => p.PuedeVer);

        public async Task<bool> PuedeCrearAsync(int usuarioId, string seccion)
            => await TienePermisoAsync(usuarioId, seccion, p => p.PuedeCrear);

        public async Task<bool> PuedeEditarAsync(int usuarioId, string seccion)
            => await TienePermisoAsync(usuarioId, seccion, p => p.PuedeEditar);

        public async Task<bool> PuedeEliminarAsync(int usuarioId, string seccion)
            => await TienePermisoAsync(usuarioId, seccion, p => p.PuedeEliminar);

        public async Task<List<string>> ObtenerSeccionesDisponiblesAsync(int usuarioId)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Id == usuarioId);

            if (usuario?.Rol?.Permisos is null) return new List<string>();

            return usuario.Rol.Permisos
                .Where(p => p.PuedeVer)
                .Select(p => p.Seccion)
                .ToList();
        }

        public async Task<List<Rol>> ObtenerRolesAsync()
        {
            return await _context.Roles
                .AsNoTracking()
                .Where(r => r.Activo)
                .OrderBy(r => r.Id)
                .ToListAsync();
        }

        private async Task<bool> TienePermisoAsync(int usuarioId, string seccion, Func<PermisoRol, bool> selector)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Id == usuarioId);

            if (usuario?.Rol?.Permisos is null) return false;

            var permiso = usuario.Rol.Permisos.FirstOrDefault(p => p.Seccion == seccion);
            return permiso is not null && selector(permiso);
        }
    }
}
