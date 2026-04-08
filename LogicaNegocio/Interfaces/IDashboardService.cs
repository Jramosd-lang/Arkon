using LogicaNegocio.DTOs;

namespace LogicaNegocio.Interfaces
{
    public interface IDashboardService
    {
        Task<ResumenDashboard> ObtenerResumenAsync();
    }
}
