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
            var montos = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .Select(p => p.Monto)
                .ToListAsync();
            return montos.Sum();
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var montos = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig && p.MetodoPago == MetodoPago.Efectivo)
                .Select(p => p.Monto)
                .ToListAsync();
            return montos.Sum();
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            var montos = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig && p.MetodoPago == MetodoPago.Tarjeta)
                .Select(p => p.Monto)
                .ToListAsync();
            return montos.Sum();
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
            var pagos = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .Select(p => new { p.MetodoPago, p.Monto })
                .ToListAsync();

            return pagos
                .GroupBy(p => p.MetodoPago)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Monto));
        }

        private static (DateTime dia, DateTime siguiente) Rango(DateTime fecha)
        {
            var d = fecha.Date;
            return (d, d.AddDays(1));
        }
    }
}
