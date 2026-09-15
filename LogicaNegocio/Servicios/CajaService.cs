using AccesoDatos.Contexto;
using LogicaNegocio.Constantes;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    /// <summary>
    /// Caja del día en BASE EFECTIVO: los totales salen de pagos_orden (dinero
    /// realmente recibido: anticipos, abonos y saldos), no de órdenes. Así un
    /// anticipo de encargo cuenta el día que se cobra, no cuando se entrega.
    /// </summary>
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
            return await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig && p.MetodoPago == MetodoPago.Efectivo)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig && p.MetodoPago == MetodoPago.Tarjeta)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
        }

        public async Task<int> ObtenerCantidadOrdenesAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .Select(p => p.OrdenTrabajoId)
                .Distinct()
                .CountAsync();
        }

        public async Task<Dictionary<string, decimal>> ObtenerDesglosePorMetodoPagoAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var datos = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .GroupBy(p => p.MetodoPago)
                .Select(g => new { Metodo = g.Key, Total = g.Sum(x => x.Monto) })
                .ToListAsync();

            return datos.ToDictionary(d => d.Metodo, d => d.Total);
        }

        private static (DateTime dia, DateTime siguiente) Rango(DateTime fecha)
        {
            var d = fecha.Date;
            return (d, d.AddDays(1));
        }
    }
}
