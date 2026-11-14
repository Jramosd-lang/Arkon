using AccesoDatos.Contexto;
using Microsoft.EntityFrameworkCore;

namespace LogicaNegocio.Servicios
{
    /// <summary>
    /// Mantenimiento de archivos: elimina imágenes huérfanas del disco
    /// (archivos que ya no están referenciados por ningún registro de la BD).
    /// </summary>
    public class MantenimientoService
    {
        private readonly IDbContextFactory<SistemaGestionContext> _contextFactory;

        public MantenimientoService(IDbContextFactory<SistemaGestionContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        /// <summary>
        /// Elimina imágenes no referenciadas en las carpetas de imágenes/bordados
        /// dentro de <paramref name="baseDir"/>. Por seguridad, los archivos creados
        /// en las últimas 24 h nunca se borran (pueden pertenecer a formularios en curso).
        /// </summary>
        /// <returns>(archivos eliminados, bytes liberados)</returns>
        public async Task<(int Archivos, long Bytes)> LimpiarImagenesAsync(string baseDir)
        {
            var referenciadas = await ObtenerRutasReferenciadasAsync();
            var corte = DateTime.Now.AddDays(-1);

            int archivos = 0;
            long bytes = 0;

            var carpetas = new[]
            {
                Path.Combine(baseDir, "imagenes", "productos"),
                Path.Combine(baseDir, "imagenes", "variantes"),
                Path.Combine(baseDir, "bordados")
            };

            foreach (var carpeta in carpetas)
            {
                if (!Directory.Exists(carpeta)) continue;

                foreach (var archivo in Directory.EnumerateFiles(carpeta))
                {
                    try
                    {
                        if (File.GetLastWriteTime(archivo) > corte) continue; // muy reciente: no tocar
                        var ruta = Path.GetFullPath(archivo);
                        if (referenciadas.Contains(ruta)) continue;

                        var peso = new FileInfo(archivo).Length;
                        File.Delete(archivo);
                        archivos++;
                        bytes += peso;
                    }
                    catch
                    {
                        // archivo en uso o sin permisos: se intentará en la próxima limpieza
                    }
                }
            }

            // PDFs temporales de exportación: no están referenciados en la BD, así
            // que se eliminan por antigüedad (mismo criterio de 24 h de seguridad).
            var exportsDir = Path.Combine(baseDir, "exports");
            if (Directory.Exists(exportsDir))
            {
                foreach (var archivo in Directory.EnumerateFiles(exportsDir))
                {
                    try
                    {
                        if (File.GetLastWriteTime(archivo) > corte) continue;
                        var peso = new FileInfo(archivo).Length;
                        File.Delete(archivo);
                        archivos++;
                        bytes += peso;
                    }
                    catch
                    {
                        // archivo en uso: se intentará en la próxima limpieza
                    }
                }
            }

            return (archivos, bytes);
        }

        /// <summary>Ejecuta la limpieza como máximo una vez cada 24 horas.</summary>
        public async Task LimpiarImagenesDiarioAsync(string baseDir)
        {
            var marca = Path.Combine(baseDir, "mantenimiento_imagenes_utc.txt");
            if (File.Exists(marca)
                && DateTime.TryParse(File.ReadAllText(marca), out var ultima)
                && DateTime.UtcNow - ultima.ToUniversalTime() < TimeSpan.FromDays(1))
                return;

            await LimpiarImagenesAsync(baseDir);
            await File.WriteAllTextAsync(marca, DateTime.UtcNow.ToString("O"));
        }

        private async Task<HashSet<string>> ObtenerRutasReferenciadasAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var urlsProductos = await context.Productos
                .Where(p => p.UrlImagen != null)
                .Select(p => p.UrlImagen!)
                .ToListAsync();

            var urlsVariantes = await context.VariantesProductos
                .Where(v => v.UrlImagen != null)
                .Select(v => v.UrlImagen!)
                .ToListAsync();

            var urlsBordados = await context.ItemsOrdenTrabajo
                .Where(i => i.UrlImagenBordado != null)
                .Select(i => i.UrlImagenBordado!)
                .ToListAsync();

            return urlsProductos
                .Concat(urlsVariantes)
                .Concat(urlsBordados)
                .Select(u =>
                {
                    try { return Path.GetFullPath(u); }
                    catch { return ""; }
                })
                .Where(u => u != "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    }
}
