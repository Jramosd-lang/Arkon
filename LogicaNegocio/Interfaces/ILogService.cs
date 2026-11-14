using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface ILogService
    {
        Task RegistrarAsync(string categoria, string mensaje, string? detalle = null, int? usuarioId = null);
        Task<List<LogEvento>> ObtenerRecientesAsync(int cantidad = 50);
        Task<List<LogEvento>> ObtenerTodosAsync();
        Task<List<LogEvento>> ObtenerPaginaAsync(int pagina, int tamanoPagina);
        Task<int> ContarAsync();
    }
}
