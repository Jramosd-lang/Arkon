using AccesoDatos.Contexto;
using LogicaNegocio.DTOs;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class DashboardService : IDashboardService
    {
        private readonly SistemaGestionContext _context;

        public DashboardService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<ResumenDashboard> ObtenerResumenAsync()
        {
            var hoy = DateTime.UtcNow.Date;
            var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);

            var ordenesCompletadasHoy = _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion.Date == hoy
                         && (o.Estado == "entregado" || o.Estado == "completado"));

            var ordenesCompletadasMes = _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= inicioMes
                         && (o.Estado == "entregado" || o.Estado == "completado"));

            var ingresosHoy = await ordenesCompletadasHoy
                .Where(o => o.TotalMonto.HasValue)
                .SumAsync(o => (decimal?)o.TotalMonto) ?? 0m;

            var ingresosMes = await ordenesCompletadasMes
                .Where(o => o.TotalMonto.HasValue)
                .SumAsync(o => (decimal?)o.TotalMonto) ?? 0m;

            var ordenesHoy = await ordenesCompletadasHoy.CountAsync();
            var ordenesMes = await ordenesCompletadasMes.CountAsync();

            var clientesActivos = await _context.Clientes
                .CountAsync(c => c.Estado == "activo");

            var productosActivos = await _context.Productos
                .CountAsync(p => p.Estado == "activo" && p.FechaEliminacion == null);

            var productosBajoStock = await _context.ExistenciasInventario
                .CountAsync(e => e.StockMinimo.HasValue
                              && e.CantidadDisponible <= e.StockMinimo.Value);

            var ordenesPendientes = await _context.OrdenesTrabajo
                .CountAsync(o => o.Estado == "pendiente");

            var ordenesEnProceso = await _context.OrdenesTrabajo
                .CountAsync(o => o.Estado == "en_proceso");

            var ordenesCompletadas = await _context.OrdenesTrabajo
                .CountAsync(o => o.Estado == "entregado" || o.Estado == "completado");

            return new ResumenDashboard
            {
                IngresosHoy = ingresosHoy,
                IngresosMes = ingresosMes,
                OrdenesHoy = ordenesHoy,
                OrdenesMes = ordenesMes,
                ClientesActivos = clientesActivos,
                ProductosActivos = productosActivos,
                ProductosBajoStock = productosBajoStock,
                OrdenenesPendientes = ordenesPendientes,
                OrdenesEnProceso = ordenesEnProceso,
                OrdenesCompletadas = ordenesCompletadas
            };
        }
    }
}
