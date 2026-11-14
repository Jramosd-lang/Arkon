using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IClienteService
    {
        Task<List<Cliente>> ObtenerTodosAsync();
        Task<(List<Cliente> Items, int Total)> ObtenerPaginaAsync(string? estado, string? termino, int pagina, int tamanoPagina);
        Task<Cliente?> ObtenerPorIdAsync(int id);
        Task<List<Cliente>> BuscarAsync(string termino);
        Task<List<Cliente>> ObtenerActivosAsync();
        Task<Cliente> CrearAsync(Cliente cliente);
        Task<Cliente> ActualizarAsync(Cliente cliente);
        Task InactivarAsync(int id, int? usuarioId, string? motivo = null);
        Task ReactivarAsync(int id, int? usuarioId);
        Task EliminarAsync(int id);
    }
}
