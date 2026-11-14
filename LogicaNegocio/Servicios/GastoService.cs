using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    /// <summary>
    /// Gastos del negocio: insumos (hilos, entretela, etc.) y sus compras.
    /// Cada compra registra cantidad (en la unidad del insumo) y precio por unidad
    /// en ese momento (el precio puede variar entre compras). Sin atribución de
    /// usuario ni proveedor obligatorio.
    /// </summary>
    public class GastoService : IGastoService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public GastoService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        // ─── Insumos ───

        public async Task<List<Insumo>> ObtenerInsumosAsync(bool incluirInactivos = false)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Insumos
                .AsNoTracking()
                .Where(i => incluirInactivos || i.Activo)
                .OrderBy(i => i.Nombre)
                .ToListAsync();
        }

        public async Task<Insumo> CrearInsumoAsync(string nombre, string unidad)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre del insumo es obligatorio.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            var insumo = new Insumo
            {
                Nombre = nombre.Trim(),
                Unidad = string.IsNullOrWhiteSpace(unidad) ? "unidad" : unidad.Trim(),
                Activo = true
            };
            context.Insumos.Add(insumo);
            await context.SaveChangesAsync();
            return insumo;
        }

        public async Task ActualizarInsumoAsync(int id, string nombre, string unidad)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var insumo = await context.Insumos.FindAsync(id);
            if (insumo is null) return;
            insumo.Nombre = nombre.Trim();
            insumo.Unidad = string.IsNullOrWhiteSpace(unidad) ? insumo.Unidad : unidad.Trim();
            await context.SaveChangesAsync();
        }

        /// <summary>Desactiva el insumo (no se borra: conserva el histórico de compras).</summary>
        public async Task DesactivarInsumoAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var insumo = await context.Insumos.FindAsync(id);
            if (insumo is null) return;
            insumo.Activo = false;
            await context.SaveChangesAsync();
        }

        // ─── Compras de insumos ───

        public async Task<CompraInsumo> RegistrarCompraAsync(int insumoId, decimal cantidad, decimal precioUnitario, string? observaciones = null)
        {
            if (cantidad <= 0)
                throw new InvalidOperationException("La cantidad comprada debe ser mayor a 0.");
            if (precioUnitario < 0)
                throw new InvalidOperationException("El precio por unidad no puede ser negativo.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            var insumo = await context.Insumos.FindAsync(insumoId)
                ?? throw new InvalidOperationException("El insumo no existe.");

            var compra = new CompraInsumo
            {
                InsumoId = insumoId,
                Fecha = DateTime.Now,
                Cantidad = cantidad,
                PrecioUnitario = precioUnitario,
                Total = Math.Round(cantidad * precioUnitario, 2, MidpointRounding.AwayFromZero),
                Observaciones = observaciones
            };
            context.ComprasInsumos.Add(compra);
            await context.SaveChangesAsync();
            return compra;
        }

        public async Task EliminarCompraAsync(int compraId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var compra = await context.ComprasInsumos.FindAsync(compraId);
            if (compra is null) return;
            context.ComprasInsumos.Remove(compra);
            await context.SaveChangesAsync();
        }

        /// <summary>Compras en un rango (con insumo), descendente por fecha.</summary>
        public async Task<List<CompraInsumo>> ObtenerComprasAsync(DateTime desde, DateTime hasta)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ComprasInsumos
                .AsNoTracking()
                .Include(c => c.Insumo)
                .Where(c => c.Fecha >= desde && c.Fecha < hasta)
                .OrderByDescending(c => c.Fecha)
                .ToListAsync();
        }

        public async Task<decimal> ObtenerTotalGastosAsync(DateTime desde, DateTime hasta)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return MonedaHelper.DesdeDouble(await context.ComprasInsumos
                .Where(c => c.Fecha >= desde && c.Fecha < hasta)
                .SumAsync(c => (double?)c.Total) ?? 0d);
        }

        /// <summary>Gasto total por insumo en un rango (para el reporte semanal/mensual).</summary>
        public async Task<Dictionary<string, decimal>> ObtenerGastoPorInsumoAsync(DateTime desde, DateTime hasta)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var filas = await context.ComprasInsumos
                .AsNoTracking()
                .Include(c => c.Insumo)
                .Where(c => c.Fecha >= desde && c.Fecha < hasta)
                .GroupBy(c => c.Insumo!.Nombre)
                .Select(g => new { Insumo = g.Key, Total = g.Sum(x => (double?)x.Total) ?? 0d })
                .ToListAsync();

            return filas
                .OrderByDescending(x => x.Total)
                .ToDictionary(x => x.Insumo, x => MonedaHelper.DesdeDouble(x.Total));
        }

        /// <summary>Historico anual: total de gastos por mes de los últimos 12 meses.</summary>
        public async Task<Dictionary<(int Año, int Mes), decimal>> ObtenerGastoPorMesAsync(int meses = 12)
        {
            var inicio = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-(meses - 1));

            await using var context = await _contextFactory.CreateDbContextAsync();
            var filas = await context.ComprasInsumos
                .AsNoTracking()
                .Where(c => c.Fecha >= inicio)
                .GroupBy(c => new { c.Fecha.Year, c.Fecha.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => (double?)x.Total) ?? 0d })
                .ToListAsync();

            return filas.ToDictionary(
                x => (x.Year, x.Month),
                x => MonedaHelper.DesdeDouble(x.Total));
        }
    }

    /// <summary>Conversión double→decimal para agregados SQLite (decimal no se suma en SQL).</summary>
    internal static class MonedaHelper
    {
        public static decimal DesdeDouble(double valor)
            => Math.Round((decimal)valor, 2, MidpointRounding.AwayFromZero);
    }
}
