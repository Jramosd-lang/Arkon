using AccesoDatos.Contexto;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class CajaService : ICajaService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public CajaService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<decimal> ObtenerTotalDiarioAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var totales = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.TotalMonto.HasValue
                         && (o.Estado == EstadoOrden.Entregado || o.Estado == EstadoOrden.Completado))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            return totales.Sum();
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var totales = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.MetodoPago == MetodoPago.Efectivo
                         && o.TotalMonto.HasValue
                         && (o.Estado == EstadoOrden.Entregado || o.Estado == EstadoOrden.Completado))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            return totales.Sum();
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var totales = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.MetodoPago == MetodoPago.Tarjeta
                         && o.TotalMonto.HasValue
                         && (o.Estado == EstadoOrden.Entregado || o.Estado == EstadoOrden.Completado))
                .Select(o => o.TotalMonto!.Value)
                .ToListAsync();
            return totales.Sum();
        }

        public async Task<int> ObtenerCantidadOrdenesAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return await context.OrdenesTrabajo
                .CountAsync(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                              && (o.Estado == EstadoOrden.Entregado || o.Estado == EstadoOrden.Completado));
        }

        public async Task<Dictionary<string, decimal>> ObtenerDesglosePorMetodoPagoAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var datos = await context.OrdenesTrabajo
                .Where(o => o.FechaCreacion >= dia && o.FechaCreacion < sig
                         && o.MetodoPago != null
                         && o.TotalMonto.HasValue
                         && (o.Estado == EstadoOrden.Entregado || o.Estado == EstadoOrden.Completado))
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
