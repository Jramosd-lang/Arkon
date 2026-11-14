using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class AutorizacionService : IAutorizacionService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public AutorizacionService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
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
            await using var context = await _contextFactory.CreateDbContextAsync();
            var usuario = await context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Id == usuarioId && u.Estado == Estado.Activo);

            if (usuario?.Rol?.Permisos is null) return new List<string>();

            return usuario.Rol.Permisos
                .Where(p => p.PuedeVer)
                .Select(p => p.Seccion)
                .ToList();
        }

        public async Task<List<Rol>> ObtenerRolesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Roles
                .AsNoTracking()
                .Where(r => r.Activo)
                .OrderBy(r => r.Id)
                .ToListAsync();
        }

        private async Task<bool> TienePermisoAsync(int usuarioId, string seccion, Func<PermisoRol, bool> selector)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var usuario = await context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .ThenInclude(r => r.Permisos)
                .FirstOrDefaultAsync(u => u.Id == usuarioId && u.Estado == Estado.Activo);

            if (usuario?.Rol?.Permisos is null) return false;

            var permiso = usuario.Rol.Permisos.FirstOrDefault(p => p.Seccion == seccion);
            return permiso is not null && selector(permiso);
        }
    }
}
