using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class EmpresaService : IEmpresaService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public EmpresaService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<ConfiguracionEmpresa> ObtenerAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var config = await context.ConfiguracionEmpresa.FirstOrDefaultAsync();
            if (config is null)
            {
                config = new ConfiguracionEmpresa
                {
                    Nombre = "Mi Empresa",
                    IvaPorcentaje = 19m,
                    Ciudad = "Colombia",
                    PieFactura = "Gracias por su compra."
                };
                context.ConfiguracionEmpresa.Add(config);
                await context.SaveChangesAsync();
            }
            return config;
        }

        public async Task<ConfiguracionEmpresa> GuardarAsync(ConfiguracionEmpresa config)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var existente = await context.ConfiguracionEmpresa.FirstOrDefaultAsync();
            if (existente is null)
            {
                context.ConfiguracionEmpresa.Add(config);
            }
            else
            {
                existente.Nombre = config.Nombre;
                existente.Nit = config.Nit;
                existente.Direccion = config.Direccion;
                existente.Ciudad = config.Ciudad;
                existente.Telefono = config.Telefono;
                existente.Correo = config.Correo;
                existente.SitioWeb = config.SitioWeb;
                existente.IvaPorcentaje = config.IvaPorcentaje;
                existente.ResolucionFacturacion = config.ResolucionFacturacion;
                existente.PrefijoFactura = config.PrefijoFactura;
                existente.PieFactura = config.PieFactura;
                existente.SimboloMoneda = config.SimboloMoneda;
            }
            await context.SaveChangesAsync();
            return existente ?? config;
        }

        public async Task<string> GenerarBackupAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var dbPath = ExtraerRutaDb(context)
                ?? throw new InvalidOperationException("No se encontró el archivo de base de datos.");

            if (!File.Exists(dbPath))
                throw new InvalidOperationException("No se encontró el archivo de base de datos.");

            var backupDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ArkonBackups");
            Directory.CreateDirectory(backupDir);

            var backupName = $"arkon_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
            var backupPath = Path.Combine(backupDir, backupName);

            // Ensure all changes are flushed
            await context.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL)");
            File.Copy(dbPath, backupPath, true);

            var verificacion = await VerificadorRespaldoSqlite.VerificarAsync(backupPath);
            if (!verificacion.EsValido)
            {
                File.Delete(backupPath);
                throw new InvalidOperationException($"El respaldo generado no superó la verificación: {verificacion.Mensaje}");
            }

            return backupPath;
        }

        public Task<ResultadoVerificacionRespaldo> VerificarBackupAsync(string rutaBackup)
            => VerificadorRespaldoSqlite.VerificarAsync(rutaBackup);

        /// <summary>
        /// Restaura la base de datos activa desde un archivo de respaldo.
        /// Valida que sea una BD SQLite antes de reemplazar. Requiere reiniciar la app.
        /// </summary>
        public async Task<string> RestaurarBackupAsync(string rutaBackup)
        {
            if (!File.Exists(rutaBackup))
                throw new InvalidOperationException("El archivo de respaldo no existe.");

            var verificacion = await VerificadorRespaldoSqlite.VerificarAsync(rutaBackup);
            if (!verificacion.EsValido)
                throw new InvalidOperationException($"El respaldo no superó la verificación: {verificacion.Mensaje}");

            await using var context = await _contextFactory.CreateDbContextAsync();
            var dbPath = ExtraerRutaDb(context)
                ?? throw new InvalidOperationException("No se pudo ubicar la base de datos activa.");
            var resguardoPrevio = $"{dbPath}.antes_restauracion_{DateTime.UtcNow:yyyyMMddHHmmss}.db";

            await context.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL)");
            File.Copy(dbPath, resguardoPrevio, overwrite: false);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Copy(rutaBackup, dbPath, overwrite: true);

            foreach (var extra in new[] { dbPath + "-wal", dbPath + "-shm" })
                if (File.Exists(extra)) File.Delete(extra);

            return dbPath;
        }

        private static string? ExtraerRutaDb(SistemaGestionContext context)
        {
            var connStr = context.Database.GetConnectionString() ?? "";
            return connStr
                .Split(';')
                .Select(s => s.Trim())
                .FirstOrDefault(s => s.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
                ?.Substring("Data Source=".Length)
                .Trim();
        }
    }
}
