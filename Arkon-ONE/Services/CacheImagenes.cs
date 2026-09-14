using System.Collections.Concurrent;

namespace Arkon_ONE.Services
{
    /// <summary>
    /// Cache en memoria de imágenes de bordado (ruta → data URI base64).
    /// Evita re-leer los archivos del disco en cada render de Blazor.
    /// </summary>
    public sealed class CacheImagenes
    {
        private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.Ordinal);

        public string Obtener(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            if (url.StartsWith("data:") || url.StartsWith("http")) return url;

            return _cache.GetOrAdd(url, Cargar);
        }

        /// <summary>
        /// Precarga fuera del hilo de UI las imágenes aún no cacheadas.
        /// Llamar después de cargar los datos (antes del primer render que las use).
        /// </summary>
        public async Task PrecargarAsync(IEnumerable<string?> urls)
        {
            var rutas = urls
                .Where(u => !string.IsNullOrWhiteSpace(u)
                            && !u.StartsWith("data:") && !u.StartsWith("http"))
                .Distinct()
                .ToList();

            foreach (var ruta in rutas)
                await Task.Run(() => Obtener(ruta));
        }

        private static string Cargar(string ruta)
        {
            try
            {
                var full = Path.GetFullPath(ruta);
                if (!File.Exists(full)) return "";

                var mime = MimeFromExt(Path.GetExtension(full));
                return $"data:{mime};base64,{Convert.ToBase64String(File.ReadAllBytes(full))}";
            }
            catch
            {
                return "";
            }
        }

        private static string MimeFromExt(string ext) => ext.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream"
        };
    }
}
