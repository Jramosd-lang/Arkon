using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IInventarioService
    {
        Task<List<ExistenciaInventario>> ObtenerExistenciasAsync();
        Task<Dictionary<int, int>> ObtenerStockPorProductoAsync();
        Task<List<VarianteProducto>> ObtenerVariantesActivasAsync();
        Task<int> ObtenerUbicacionPrincipalIdAsync();
        Task<ExistenciaInventario?> ObtenerPorVarianteAsync(int varianteId);
        Task<List<ExistenciaInventario>> ObtenerBajoStockAsync();
        Task RegistrarMovimientoAsync(MovimientoInventario movimiento);
        Task<List<MovimientoInventario>> ObtenerMovimientosAsync(int existenciaId);
        Task AjustarStockAsync(int existenciaId, int cantidad, string tipoMovimiento, int usuarioId, string? observaciones = null);
        Task ActualizarLimitesAsync(int existenciaId, int? stockMinimo, int? stockMaximo);
    }
}
