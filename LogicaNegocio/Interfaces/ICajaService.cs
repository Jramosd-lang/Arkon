namespace LogicaNegocio.Interfaces
{
    public interface ICajaService
    {
        Task<LogicaNegocio.Servicios.DesgloseCajaDia> ObtenerResumenDiaAsync(DateTime fecha);
        Task<decimal> ObtenerTotalDiarioAsync(DateTime fecha);
        Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha);
        Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha);
        Task<int> ObtenerCantidadOrdenesAsync(DateTime fecha);
        Task<Dictionary<string, decimal>> ObtenerDesglosePorMetodoPagoAsync(DateTime fecha);
    }
}
