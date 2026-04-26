using LogicaNegocio.DTOs;
using LogicaNegocio.Interfaces;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Arkon_ONE.Services
{
    /// <summary>
    /// Envía reportes diarios a Firebase Realtime Database vía REST API.
    ///
    /// Configuración (usar Configuración → Firebase en la app):
    ///   "firebase_db_url"    → URL de la base de datos, ej: https://tu-proyecto-default-rtdb.firebaseio.com
    ///   "firebase_db_secret" → Secreto de la BD (opcional; déjalo vacío si usas reglas públicas de escritura en dev)
    ///
    /// Los datos se guardan en: {DatabaseUrl}/reportes_diarios/{YYYYMMDD}.json
    /// </summary>
    public class FirebaseService : IFirebaseService
    {
        public bool EstaConfigurado()
        {
            var url = SecureStorage.Default.GetAsync("firebase_db_url").Result ?? Preferences.Get("firebase_db_url", "");
            return !string.IsNullOrEmpty(url) && url.StartsWith("https://");
        }

        public async Task<bool> EnviarReporteDiarioAsync(ReporteDiario reporte)
        {
            var baseUrl = (await SecureStorage.Default.GetAsync("firebase_db_url") ?? Preferences.Get("firebase_db_url", "")).Trim().TrimEnd('/');
            var secret  = (await SecureStorage.Default.GetAsync("firebase_db_secret") ?? Preferences.Get("firebase_db_secret", "")).Trim();

            if (string.IsNullOrEmpty(baseUrl)) return false;

            var fechaKey = reporte.Fecha.Replace("-", ""); // "20260417"
            var url = $"{baseUrl}/reportes_diarios/{fechaKey}.json";
            if (!string.IsNullOrEmpty(secret))
                url += $"?auth={Uri.EscapeDataString(secret)}";

            try
            {
                using var http = new HttpClient();
                http.Timeout = TimeSpan.FromSeconds(15);
                var json    = JsonSerializer.Serialize(reporte);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await http.PutAsync(url, content);
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        public async Task<ReporteDiario?> ObtenerReporteDiarioAsync(DateTime fecha)
        {
            var (baseUrl, secret) = await GetCredencialesAsync();
            if (string.IsNullOrEmpty(baseUrl)) return null;

            var fechaKey = fecha.ToString("yyyyMMdd");
            var url = $"{baseUrl}/reportes_diarios/{fechaKey}.json";
            if (!string.IsNullOrEmpty(secret))
                url += $"?auth={Uri.EscapeDataString(secret)}";

            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                var json = await http.GetStringAsync(url);
                if (json == "null" || string.IsNullOrWhiteSpace(json)) return null;
                return JsonSerializer.Deserialize<ReporteDiario>(json);
            }
            catch { return null; }
        }

        public async Task<List<DateTime>> ListarFechasConReporteAsync(int dias = 30)
        {
            var (baseUrl, secret) = await GetCredencialesAsync();
            if (string.IsNullOrEmpty(baseUrl)) return new();

            var resultado = new List<DateTime>();
            var hoy = DateTime.UtcNow.Date;

            var tasks = Enumerable.Range(0, dias)
                .Select(i => hoy.AddDays(-i))
                .Select(async fecha =>
                {
                    var fechaKey = fecha.ToString("yyyyMMdd");
                    var url = $"{baseUrl}/reportes_diarios/{fechaKey}.json";
                    if (!string.IsNullOrEmpty(secret))
                        url += $"?auth={Uri.EscapeDataString(secret)}";
                    try
                    {
                        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                        var json = await http.GetStringAsync(url);
                        return (fecha, existe: json != "null" && !string.IsNullOrWhiteSpace(json));
                    }
                    catch { return (fecha, existe: false); }
                });

            var resultados = await Task.WhenAll(tasks);
            return resultados.Where(r => r.existe).Select(r => r.fecha).OrderByDescending(d => d).ToList();
        }

        private async Task<(string url, string secret)> GetCredencialesAsync()
        {
            var url    = (await SecureStorage.Default.GetAsync("firebase_db_url")    ?? Preferences.Get("firebase_db_url", "")).Trim().TrimEnd('/');
            var secret = (await SecureStorage.Default.GetAsync("firebase_db_secret") ?? Preferences.Get("firebase_db_secret", "")).Trim();
            return (url, secret);
        }
    }
}
