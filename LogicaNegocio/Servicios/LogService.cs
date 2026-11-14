using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    /// <summary>
    /// Persistencia real del log de eventos del sistema (configuración, seguridad, backups).
    /// Reemplaza el log ficticio en memoria de la página Configuración.
    /// </summary>
    public class LogService : ILogService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public LogService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task RegistrarAsync(string categoria, string mensaje, string? detalle = null, int? usuarioId = null)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                context.LogEventos.Add(new LogEvento
                {
                    FechaHora = DateTime.Now,
                    Categoria = Truncar(categoria, 30),
                    Mensaje = Truncar(mensaje, 500),
                    Detalle = detalle is null ? null : Truncar(detalle, 100),
                    UsuarioId = usuarioId
                });
                await context.SaveChangesAsync();
            }
            catch
            {
                // El log nunca debe romper la operación de negocio que lo origina.
            }
        }

        public async Task<List<LogEvento>> ObtenerRecientesAsync(int cantidad = 50)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.LogEventos
                .AsNoTracking()
                .OrderByDescending(l => l.FechaHora)
                .Take(cantidad)
                .ToListAsync();
        }

        public async Task<List<LogEvento>> ObtenerTodosAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.LogEventos
                .AsNoTracking()
                .Include(l => l.Usuario)
                .OrderByDescending(l => l.FechaHora)
                .ToListAsync();
        }

        public async Task<List<LogEvento>> ObtenerPaginaAsync(int pagina, int tamanoPagina)
        {
            pagina = Math.Max(1, pagina);
            tamanoPagina = Math.Clamp(tamanoPagina, 1, 200);

            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.LogEventos
                .AsNoTracking()
                .Include(l => l.Usuario)
                .OrderByDescending(l => l.FechaHora)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();
        }

        public async Task<int> ContarAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.LogEventos.CountAsync();
        }

        private static string Truncar(string valor, int max)
            => valor.Length <= max ? valor : valor[..max];
    }
}
