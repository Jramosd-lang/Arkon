using AccesoDatos.Contexto;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class CajaService : ICajaService
    {
        private readonly SistemaGestionContext _context;

        public CajaService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<decimal> ObtenerTotalDiarioAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            return await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion.Date == dia
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .SumAsync(o => o.TotalMonto!.Value);
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            return await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion.Date == dia
                         && o.MetodoPago == "efectivo"
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .SumAsync(o => o.TotalMonto!.Value);
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            return await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion.Date == dia
                         && o.MetodoPago == "tarjeta"
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .SumAsync(o => o.TotalMonto!.Value);
        }

        public async Task<int> ObtenerCantidadOrdenesAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            return await _context.OrdenesTrabajo
                .CountAsync(o => o.FechaCreacion.Date == dia
                              && (o.Estado == "entregado" || o.Estado == "completado"));
        }

        public async Task<Dictionary<string, decimal>> ObtenerDesglosePorMetodoPagoAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            var resultados = await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion.Date == dia
                         && o.MetodoPago != null
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .GroupBy(o => o.MetodoPago!)
                .Select(g => new { MetodoPago = g.Key, Total = g.Sum(o => o.TotalMonto!.Value) })
                .ToListAsync();

            return resultados.ToDictionary(r => r.MetodoPago, r => r.Total);
        }
    }
}
