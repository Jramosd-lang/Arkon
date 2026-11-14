namespace Arkon_ONE.Services
{
    /// <summary>
    /// Cache en memoria de imágenes de bordado (ruta → data URI base64) con límite LRU.
    /// Sin límite, un ERP con miles de órdenes acumulaba cientos de MB en RAM
    /// (cada imagen puede pesar 5-6 MB y base64 crece ~33%). Ahora:
    /// máx. 60 entradas y ~64 MB; lo más antiguo se desaloja.
    /// </summary>
    public sealed class CacheImagenes
    {
        private const int MaxEntradas = 60;
        private const long PresupuestoBytes = 64L * 1024 * 1024;

        private readonly object _lock = new();
        private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
        private readonly List<string> _ordenLru = new(); // [0] = más antigua
        private long _bytesAproximados;

        public string Obtener(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            if (url.StartsWith("data:") || url.StartsWith("http")) return url;

            lock (_lock)
            {
                if (_cache.TryGetValue(url, out var hit))
                {
                    Tocar(url);
                    return hit;
                }
            }

            // Cargar fuera del lock: es IO de disco, no queremos bloquear el cache
            var cargada = Cargar(url);

            lock (_lock)
            {
                if (_cache.TryGetValue(url, out var existente))
                {
                    Tocar(url);
                    return existente;
                }

                _cache[url] = cargada;
                _ordenLru.Remove(url);
                _ordenLru.Add(url);
                _bytesAproximados += (long)cargada.Length * 2; // UTF-16 aproximado

                while (_ordenLru.Count > MaxEntradas
                       || (_bytesAproximados > PresupuestoBytes && _ordenLru.Count > 1))
                {
                    var masAntigua = _ordenLru[0];
                    _ordenLru.RemoveAt(0);
                    if (_cache.Remove(masAntigua, out var vieja))
                        _bytesAproximados -= (long)vieja.Length * 2;
                }
            }

            return cargada;
        }

        /// <summary>
        /// Precarga fuera del hilo de UI las imágenes aún no cacheadas.
        /// Llamar con la lista acotada a lo visible (no todo el histórico).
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

        private void Tocar(string url)
        {
            // Mover al final (más recientemente usada). Llamar con el lock tomado.
            _ordenLru.Remove(url);
            _ordenLru.Add(url);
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
