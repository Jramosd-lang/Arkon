using Entidades;

namespace LogicaNegocio.Interfaces
{
    public interface IEmpresaService
    {
        Task<ConfiguracionEmpresa> ObtenerAsync();
        Task<ConfiguracionEmpresa> GuardarAsync(ConfiguracionEmpresa config);
        Task<string> GenerarBackupAsync();
    }
}
