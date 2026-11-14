using LogicaNegocio.DTOs;

namespace LogicaNegocio.Interfaces
{
    public interface IFirebaseService
    {
        /// <summary>Devuelve true si la URL y el secreto de Firebase Realtime Database están configurados.</summary>
        Task<bool> EstaConfiguradoAsync();

        /// <summary>Envía el reporte diario. Retorna true si exitoso.</summary>
        Task<bool> EnviarReporteDiarioAsync(ReporteDiario reporte);

        /// <summary>Lee el reporte de una fecha. Retorna null si no existe o error.</summary>
        Task<ReporteDiario?> ObtenerReporteDiarioAsync(DateTime fecha);

        /// <summary>Lista las fechas que tienen reporte (últimos N días).</summary>
        Task<List<DateTime>> ListarFechasConReporteAsync(int dias = 30);
    }
}
