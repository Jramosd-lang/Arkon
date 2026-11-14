using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.DTOs;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace LogicaNegocio.Servicios
{
    /// <summary>
    /// Reportes de cierre diario de caja persistidos en la base de datos LOCAL
    /// (antes se guardaban/leían desde Firebase). Un reporte por día (upsert por fecha).
    /// </summary>
    public class ReporteService : IReporteService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public ReporteService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task GuardarAsync(ReporteDiario reporte)
        {
            var fechaKey = reporte.Fecha;

            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var tx = await context.Database.BeginTransactionAsync();

            var existente = await context.ReportesDiarios
                .FirstOrDefaultAsync(r => r.Fecha == fechaKey);

            if (existente is null)
            {
                context.ReportesDiarios.Add(MapearAEntidad(reporte));
            }
            else
            {
                // Re-cierre del mismo día: el último guardado es el válido (upsert)
                var actualizado = MapearAEntidad(reporte);
                existente.NombreEmpresa = actualizado.NombreEmpresa;
                existente.SaldoApertura = actualizado.SaldoApertura;
                existente.TotalDiario = actualizado.TotalDiario;
                existente.TotalEfectivo = actualizado.TotalEfectivo;
                existente.TotalTarjeta = actualizado.TotalTarjeta;
                existente.TotalOtros = actualizado.TotalOtros;
                existente.DineroEsperadoEnCaja = actualizado.DineroEsperadoEnCaja;
                existente.DineroEsperadoNoEfectivo = actualizado.DineroEsperadoNoEfectivo;
                existente.CantidadOrdenes = actualizado.CantidadOrdenes;
                existente.HoraCierre = actualizado.HoraCierre;
                existente.CerradoPor = actualizado.CerradoPor;
                existente.Observaciones = actualizado.Observaciones;
                existente.DesgloseJson = actualizado.DesgloseJson;
                existente.ProductosVendidosJson = actualizado.ProductosVendidosJson;
                existente.IncidentesJson = actualizado.IncidentesJson;
            }

            await context.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task<ReporteDiario?> ObtenerPorFechaAsync(DateTime fecha)
        {
            var fechaKey = fecha.ToString("yyyy-MM-dd");

            await using var context = await _contextFactory.CreateDbContextAsync();
            var entidad = await context.ReportesDiarios
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Fecha == fechaKey);

            return entidad is null ? null : MapearADto(entidad);
        }

        public async Task<List<DateTime>> ObtenerFechasConReporteAsync(int dias = 30)
        {
            var desde = DateTime.Now.Date.AddDays(-(Math.Max(dias, 1) - 1)).ToString("yyyy-MM-dd");

            await using var context = await _contextFactory.CreateDbContextAsync();
            var fechas = await context.ReportesDiarios
                .AsNoTracking()
                .Where(r => string.Compare(r.Fecha, desde) >= 0)
                .OrderByDescending(r => r.Fecha)
                .Select(r => r.Fecha)
                .ToListAsync();

            return fechas
                .Select(f => DateTime.TryParse(f, out var d) ? d : DateTime.MinValue)
                .Where(d => d != DateTime.MinValue)
                .ToList();
        }

        // ─── Mapeo ───

        private static ReporteDiarioCaja MapearAEntidad(ReporteDiario dto)
            => new()
            {
                Fecha = dto.Fecha,
                NombreEmpresa = dto.NombreEmpresa,
                SaldoApertura = dto.SaldoApertura,
                TotalDiario = dto.TotalDiario,
                TotalEfectivo = dto.TotalEfectivo,
                TotalTarjeta = dto.TotalTarjeta,
                TotalOtros = dto.TotalOtros,
                DineroEsperadoEnCaja = dto.DineroEsperadoEnCaja,
                DineroEsperadoNoEfectivo = dto.DineroEsperadoNoEfectivo,
                CantidadOrdenes = dto.CantidadOrdenes,
                HoraCierre = dto.HoraCierre,
                CerradoPor = dto.CerradoPor,
                Observaciones = dto.Observaciones,
                DesgloseJson = JsonSerializer.Serialize(dto.Desglose, JsonOptions),
                ProductosVendidosJson = JsonSerializer.Serialize(dto.ProductosVendidos, JsonOptions),
                IncidentesJson = JsonSerializer.Serialize(dto.Incidentes, JsonOptions)
            };

        private static ReporteDiario MapearADto(ReporteDiarioCaja e)
            => new()
            {
                Fecha = e.Fecha,
                NombreEmpresa = e.NombreEmpresa,
                SaldoApertura = e.SaldoApertura,
                TotalDiario = e.TotalDiario,
                TotalEfectivo = e.TotalEfectivo,
                TotalTarjeta = e.TotalTarjeta,
                TotalOtros = e.TotalOtros,
                DineroEsperadoEnCaja = e.DineroEsperadoEnCaja,
                DineroEsperadoNoEfectivo = e.DineroEsperadoNoEfectivo,
                CantidadOrdenes = e.CantidadOrdenes,
                HoraCierre = e.HoraCierre,
                CerradoPor = e.CerradoPor,
                Observaciones = e.Observaciones,
                Desglose = Deserializar<Dictionary<string, decimal>>(e.DesgloseJson) ?? new(),
                ProductosVendidos = Deserializar<List<ProductoVendidoDto>>(e.ProductosVendidosJson) ?? new(),
                Incidentes = Deserializar<List<IncidenteDto>>(e.IncidentesJson) ?? new()
            };

        private static T? Deserializar<T>(string json)
        {
            try { return JsonSerializer.Deserialize<T>(json, JsonOptions); }
            catch { return default; }
        }
    }
}
