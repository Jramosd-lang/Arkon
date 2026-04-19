using LogicaNegocio.DTOs;

namespace LogicaNegocio.Interfaces
{
    public interface IFirebaseService
    {
        /// <summary>Devuelve true si la URL de Firebase Realtime Database está configurada.</summary>
        bool EstaConfigurado();

        /// <summary>
        /// Envía el reporte diario a Firebase Realtime Database.
        /// URL: {DatabaseUrl}/reportes_diarios/{fecha}.json
        /// Retorna true si exitoso.
        /// </summary>
        Task<bool> EnviarReporteDiarioAsync(ReporteDiario reporte);
    }
}
