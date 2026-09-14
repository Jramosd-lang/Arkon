using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IOrdenTrabajoService
    {
        Task<List<OrdenTrabajo>> ObtenerTodosAsync();
        Task<OrdenTrabajo?> ObtenerPorIdAsync(int id);
        Task<List<OrdenTrabajo>> ObtenerPorClienteAsync(int clienteId);
        Task<List<OrdenTrabajo>> ObtenerPorEstadoAsync(string estado);
        Task<List<OrdenTrabajo>> ObtenerHoyAsync();
        Task<List<OrdenTrabajo>> ObtenerPorFechaAsync(DateTime fecha);
        Task<OrdenTrabajo> CrearAsync(OrdenTrabajo orden);
        Task<OrdenTrabajo> ActualizarAsync(OrdenTrabajo orden);
        Task CambiarEstadoAsync(int id, string nuevoEstado);
        Task EliminarAsync(int id);
    }
}
