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

        /// <summary>
        /// Un solo query GROUP BY método de pago para todo el día: total, efectivo,
        /// tarjeta, otros y desglose se derivan de esta agregación en SQL.
        /// SQLite no suma decimal: se suma double y se convierte con Moneda.DesdeDouble.
        /// </summary>
        public async Task<DesgloseCajaDia> ObtenerResumenDiaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);

            var desglose = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .GroupBy(p => p.MetodoPago)
                .Select(g => new { Metodo = g.Key, Total = g.Sum(x => (double?)x.Monto) ?? 0d })
                .ToListAsync();

            var ordenes = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .Select(p => p.OrdenTrabajoId)
                .Distinct()
                .CountAsync();

            return new DesgloseCajaDia
            {
                TotalDiario      = Moneda.DesdeDouble(desglose.Sum(x => x.Total)),
                TotalEfectivo    = Moneda.DesdeDouble(desglose.Where(x => x.Metodo == MetodoPago.Efectivo).Sum(x => x.Total)),
                TotalTarjeta     = Moneda.DesdeDouble(desglose.Where(x => x.Metodo == MetodoPago.Tarjeta).Sum(x => x.Total)),
                CantidadOrdenes  = ordenes,
                Desglose         = desglose.ToDictionary(x => x.Metodo, x => Moneda.DesdeDouble(x.Total))
            };
        }

        public async Task<decimal> ObtenerTotalDiarioAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return Moneda.DesdeDouble(await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .SumAsync(p => (double?)p.Monto) ?? 0d);
        }

        public async Task<decimal> ObtenerTotalEfectivoAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return Moneda.DesdeDouble(await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig && p.MetodoPago == MetodoPago.Efectivo)
                .SumAsync(p => (double?)p.Monto) ?? 0d);
        }

        public async Task<decimal> ObtenerTotalTarjetaAsync(DateTime fecha)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var (dia, sig) = Rango(fecha);
            return Moneda.DesdeDouble(await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig && p.MetodoPago == MetodoPago.Tarjeta)
                .SumAsync(p => (double?)p.Monto) ?? 0d);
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
            var filas = await context.PagosOrden
                .Where(p => p.Fecha >= dia && p.Fecha < sig)
                .GroupBy(p => p.MetodoPago)
                .Select(g => new { Metodo = g.Key, Total = g.Sum(x => (double?)x.Monto) ?? 0d })
                .ToListAsync();
            return filas.ToDictionary(x => x.Metodo, x => Moneda.DesdeDouble(x.Total));
        }

        private static (DateTime dia, DateTime siguiente) Rango(DateTime fecha)
        {
            var d = fecha.Date;
            return (d, d.AddDays(1));
        }
    }

    /// <summary>Agregados del día derivados de una sola consulta GROUP BY.</summary>
    public record DesgloseCajaDia
    {
        public decimal TotalDiario { get; init; }
        public decimal TotalEfectivo { get; init; }
        public decimal TotalTarjeta { get; init; }
        public decimal TotalOtros => TotalDiario - TotalEfectivo - TotalTarjeta;
        public int CantidadOrdenes { get; init; }
        public Dictionary<string, decimal> Desglose { get; init; } = new();
    }
}
