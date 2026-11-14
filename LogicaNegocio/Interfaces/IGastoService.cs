using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IGastoService
    {
        Task<List<Insumo>> ObtenerInsumosAsync(bool incluirInactivos = false);
        Task<Insumo> CrearInsumoAsync(string nombre, string unidad);
        Task ActualizarInsumoAsync(int id, string nombre, string unidad);
        Task DesactivarInsumoAsync(int id);

        Task<CompraInsumo> RegistrarCompraAsync(int insumoId, decimal cantidad, decimal precioUnitario, string? observaciones = null);
        Task EliminarCompraAsync(int compraId);
        Task<List<CompraInsumo>> ObtenerComprasAsync(DateTime desde, DateTime hasta);
        Task<decimal> ObtenerTotalGastosAsync(DateTime desde, DateTime hasta);
        Task<Dictionary<string, decimal>> ObtenerGastoPorInsumoAsync(DateTime desde, DateTime hasta);
        Task<Dictionary<(int Año, int Mes), decimal>> ObtenerGastoPorMesAsync(int meses = 12);
    }
}
