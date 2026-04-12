using AccesoDatos.Contexto;
using Entidades;
using LogicaNegocio.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    public class EmpresaService : IEmpresaService
    {
        private readonly SistemaGestionContext _context;

        public EmpresaService(SistemaGestionContext context)
        {
            _context = context;
        }

        public async Task<ConfiguracionEmpresa> ObtenerAsync()
        {
            var config = await _context.ConfiguracionEmpresa.FirstOrDefaultAsync();
            if (config is null)
            {
                config = new ConfiguracionEmpresa
                {
                    Nombre = "Mi Empresa",
                    IvaPorcentaje = 19m,
                    Ciudad = "Colombia",
                    PieFactura = "Gracias por su compra."
                };
                _context.ConfiguracionEmpresa.Add(config);
                await _context.SaveChangesAsync();
            }
            return config;
        }

        public async Task<ConfiguracionEmpresa> GuardarAsync(ConfiguracionEmpresa config)
        {
            var existente = await _context.ConfiguracionEmpresa.FirstOrDefaultAsync();
            if (existente is null)
            {
                _context.ConfiguracionEmpresa.Add(config);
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
            }
            await _context.SaveChangesAsync();
            return existente ?? config;
        }

        public async Task<string> GenerarBackupAsync()
        {
            var connStr = _context.Database.GetConnectionString() ?? "";
            // Extract path from "Data Source=..."
            var dbPath = connStr
                .Split(';')
                .Select(s => s.Trim())
                .FirstOrDefault(s => s.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
                ?.Substring("Data Source=".Length)
                .Trim();

            if (string.IsNullOrEmpty(dbPath) || !File.Exists(dbPath))
                throw new InvalidOperationException("No se encontró el archivo de base de datos.");

            var backupDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ArkonBackups");
            Directory.CreateDirectory(backupDir);

            var backupName = $"arkon_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
            var backupPath = Path.Combine(backupDir, backupName);

            // Ensure all changes are flushed
            await _context.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL)");
            File.Copy(dbPath, backupPath, true);

            return backupPath;
        }
    }
}
