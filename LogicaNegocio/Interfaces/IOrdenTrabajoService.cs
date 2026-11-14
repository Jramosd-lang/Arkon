using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IOrdenTrabajoService
    {
        Task<List<OrdenTrabajo>> ObtenerTodosAsync(bool incluirCancelados = false);
        Task<List<OrdenTrabajo>> ObtenerVentasAsync(bool incluirCancelados = false);
        Task<(List<OrdenTrabajo> Items, int Total)> ObtenerVentasPaginaAsync(bool incluirCancelados, string? estado, int pagina, int tamanoPagina, string? terminoCliente = null);
        Task<List<OrdenTrabajo>> ObtenerVentasPorEstadosAsync(IEnumerable<string> estados, int cantidad);
        Task<List<OrdenTrabajo>> ObtenerCotizacionesAsync();
        Task<(List<OrdenTrabajo> Items, int Total)> ObtenerCotizacionesPaginaAsync(int pagina, int tamanoPagina, string? terminoCliente = null);
        Task<List<OrdenTrabajo>> BuscarPorNumeroAsync(string termino, int take = 5);
        Task<OrdenTrabajo?> ObtenerPorIdAsync(int id);
        Task<List<OrdenTrabajo>> ObtenerPorClienteAsync(int clienteId);
        Task<List<OrdenTrabajo>> ObtenerPorEstadoAsync(string estado);
        Task<List<OrdenTrabajo>> ObtenerHoyAsync();
        Task<List<OrdenTrabajo>> ObtenerPorFechaAsync(DateTime fecha);
        Task<List<OrdenTrabajo>> ObtenerConPagosEnFechaAsync(DateTime fecha);
        Task<OrdenTrabajo> CrearAsync(OrdenTrabajo orden);
        Task<OrdenTrabajo> ActualizarAsync(OrdenTrabajo orden);
        Task CambiarEstadoAsync(int id, string nuevoEstado);
        Task EliminarAsync(int id);
        Task<PagoOrden> RegistrarPagoAsync(int ordenId, decimal monto, string metodoPago, int usuarioId, string? observaciones = null);
        Task<List<PagoOrden>> ObtenerPagosAsync(int ordenId);
        Task<decimal> ObtenerSaldoPendienteAsync(int ordenId);
    }
}
