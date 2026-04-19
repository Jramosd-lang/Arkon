using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IAutorizacionService
    {
        Task<bool> PuedeVerSeccionAsync(int usuarioId, string seccion);
        Task<bool> PuedeCrearAsync(int usuarioId, string seccion);
        Task<bool> PuedeEditarAsync(int usuarioId, string seccion);
        Task<bool> PuedeEliminarAsync(int usuarioId, string seccion);
        Task<List<string>> ObtenerSeccionesDisponiblesAsync(int usuarioId);
        Task<List<Rol>> ObtenerRolesAsync();
    }
}
