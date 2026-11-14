using Entidades;
using LogicaNegocio.Servicios;

namespace LogicaNegocio.Interfaces
{
    public interface IEmpresaService
    {
        Task<ConfiguracionEmpresa> ObtenerAsync();
        Task<ConfiguracionEmpresa> GuardarAsync(ConfiguracionEmpresa config);
        Task<string> GenerarBackupAsync();
        Task<ResultadoVerificacionRespaldo> VerificarBackupAsync(string rutaBackup);
        /// <summary>Restaura la BD activa desde un archivo de respaldo validado. Requiere reiniciar la app.</summary>
        Task<string> RestaurarBackupAsync(string rutaBackup);
    }
}
