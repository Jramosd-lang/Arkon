using LogicaNegocio.DTOs;

namespace LogicaNegocio.Interfaces
{
    public interface IDashboardService
    {
        Task<ResumenDashboard> ObtenerResumenAsync();
        Task<GraficasDashboard> ObtenerGraficasAsync();
        Task<List<PuntoSerie>> ObtenerIngresosUltimosDiasAsync(int dias = 30);
        Task<List<PuntoSerie>> ObtenerIngresosUltimosMesesAsync(int meses = 12);
        Task<List<VentaProducto>> ObtenerTopProductosAsync(int top = 10, DateTime? desde = null);
        Task<List<VentaProducto>> ObtenerVentasPorProductoAsync(DateTime? desde = null, DateTime? hasta = null);
        Task<MargenReporte> ObtenerMargenAsync(DateTime desde, DateTime hasta, string granularidad = "mes");
        Task<List<PuntoSerieProducto>> ObtenerSerieTemporalProductoAsync(int? productoId, int? varianteId, int dias = 30);
        Task<List<VentaProducto>> ObtenerProductosConVentasAsync(DateTime? desde = null);
        Task<List<TopCliente>>   ObtenerTopClientesAsync(int top = 10, DateTime? desde = null);
    }
}
