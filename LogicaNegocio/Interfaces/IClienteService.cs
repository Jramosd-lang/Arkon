using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IClienteService
    {
        Task<List<Cliente>> ObtenerTodosAsync();
        Task<Cliente?> ObtenerPorIdAsync(int id);
        Task<List<Cliente>> BuscarAsync(string termino);
        Task<List<Cliente>> ObtenerActivosAsync();
        Task<Cliente> CrearAsync(Cliente cliente);
        Task<Cliente> ActualizarAsync(Cliente cliente);
        Task EliminarAsync(int id);
    }
}
