using LogicaNegocio.DTOs;

namespace LogicaNegocio.Interfaces
{
    public interface IReporteService
    {
        /// <summary>Guarda (o reemplaza, si ya existía) el reporte de cierre del día.</summary>
        Task GuardarAsync(ReporteDiario reporte);

        /// <summary>Reporte de cierre de una fecha concreta, o null si ese día no se cerró caja.</summary>
        Task<ReporteDiario?> ObtenerPorFechaAsync(DateTime fecha);

        /// <summary>Fechas con cierre dentro de los últimos N días, descendente.</summary>
        Task<List<DateTime>> ObtenerFechasConReporteAsync(int dias = 30);
    }
}
