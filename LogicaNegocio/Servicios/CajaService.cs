using AccesoDatos.Contexto;
using LogicaNegocio.Constantes;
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

        private static bool EsOrdenCerrada(string? estado) =>
            estado == EstadoOrden.Entregado || estado == EstadoOrden.Completado;

        public async Task<decimal> ObtenerTotalDiarioAsync(DateTime fecha)
        {
            var (dia, sig) = Rango(fecha);
            return await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.TotalMonto.HasValue && EsOrdenCerrada(o.Estado))
                .SumAsync(o => o.TotalMonto!.Value);
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            var (dia, sig) = Rango(fecha);
            return await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.MetodoPago == MetodoPago.Efectivo
                         && o.TotalMonto.HasValue && EsOrdenCerrada(o.Estado))
                .SumAsync(o => o.TotalMonto!.Value);
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            var (dia, sig) = Rango(fecha);
            return await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.MetodoPago == MetodoPago.Tarjeta
                         && o.TotalMonto.HasValue && EsOrdenCerrada(o.Estado))
                .SumAsync(o => o.TotalMonto!.Value);
        }

        public async Task<int> ObtenerCantidadOrdenesAsync(DateTime fecha)
        {
            var (dia, sig) = Rango(fecha);
            return await _context.OrdenesTrabajo
                .CountAsync(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                              && EsOrdenCerrada(o.Estado));
        }

        public async Task<Dictionary<string, decimal>> ObtenerDesglosePorMetodoPagoAsync(DateTime fecha)
        {
            var (dia, sig) = Rango(fecha);
            var datos = await _context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.MetodoPago != null
                         && o.TotalMonto.HasValue && EsOrdenCerrada(o.Estado))
                .Select(o => new { o.MetodoPago, Total = o.TotalMonto!.Value })
                .ToListAsync();

            return datos
                .GroupBy(d => d.MetodoPago!)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        }

        private static (DateTime dia, DateTime siguiente) Rango(DateTime fecha)
        {
            var d = fecha.Date;
            return (d, d.AddDays(1));
        }
    }
}
