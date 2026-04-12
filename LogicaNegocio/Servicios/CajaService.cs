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
            var siguiente = dia.AddDays(1);
            var totales = await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia
                         && o.FechaCreacion < siguiente
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            return totales.Sum();
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            var siguiente = dia.AddDays(1);
            var totales = await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia
                         && o.FechaCreacion < siguiente
                         && o.MetodoPago == "efectivo"
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            return totales.Sum();
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            var siguiente = dia.AddDays(1);
            var totales = await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia
                         && o.FechaCreacion < siguiente
                         && o.MetodoPago == "tarjeta"
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            return totales.Sum();
        }

        public async Task<int> ObtenerCantidadOrdenesAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            var siguiente = dia.AddDays(1);
            return await _context.OrdenesTrabajo
                .CountAsync(o => o.FechaCreacion >= dia
                              && o.FechaCreacion < siguiente
                              && (o.Estado == "entregado" || o.Estado == "completado"));
        }

        public async Task<Dictionary<string, decimal>> ObtenerDesglosePorMetodoPagoAsync(DateTime fecha)
        {
            var dia = fecha.Date;
            var siguiente = dia.AddDays(1);
            var datos = await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia
                         && o.FechaCreacion < siguiente
                         && o.MetodoPago != null
                         && o.TotalMonto.HasValue
                         && (o.Estado == "entregado" || o.Estado == "completado"))
                .Select(o => new { o.MetodoPago, Total = o.TotalMonto!.Value })
                .ToListAsync();

            return datos
                .GroupBy(d => d.MetodoPago!)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        }
    }
}
