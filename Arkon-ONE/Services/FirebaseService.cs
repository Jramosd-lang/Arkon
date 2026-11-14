using LogicaNegocio.DTOs;
using LogicaNegocio.Interfaces;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;

namespace Arkon_ONE.Services
{
    public class FirebaseService : IFirebaseService
    {
        private readonly ILogger<FirebaseService> _logger;
        private static readonly HttpClient ClienteHttp = new() { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly SemaphoreSlim LimiteConsultas = new(4, 4);

        public FirebaseService(ILogger<FirebaseService> logger) => _logger = logger;
        // URL ya codificada: https://arkon-1-default-rtdb.firebaseio.com/
        private const string B64_URL = "aHR0cHM6Ly9hcmtvbi0xLWRlZmF1bHQtcnRkYi5maXJlYmFzZWlvLmNvbS8=";

        // REEMPLAZA ESTO: Codifica tu "Secret" o "Database Secret" de Firebase en base64
        private const string B64_SECRET = "TU_SECRET_B64_AQUI";

        public async Task<bool> EstaConfiguradoAsync()
        {
            // Sin secreto real no hay autenticación posible: el placeholder no cuenta
            // como configuración válida y evita llamadas HTTP condenadas a fallar.
            var (baseUrl, secret) = await GetCredencialesAsync();
            return !string.IsNullOrEmpty(baseUrl) && !string.IsNullOrEmpty(secret);
        }

        public async Task<bool> EnviarReporteDiarioAsync(ReporteDiario reporte)
        {
            var (baseUrl, secret) = await GetCredencialesAsync();
            if (string.IsNullOrEmpty(baseUrl)) return false;

            var fechaKey = reporte.Fecha.Replace("-", "");
            var url = $"{baseUrl}/reportes_diarios/{fechaKey}.json";

            if (!string.IsNullOrEmpty(secret))
                url += $"?auth={Uri.EscapeDataString(secret)}";

            try
            {
                var json = JsonSerializer.Serialize(reporte);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await ClienteHttp.PutAsync(url, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Firebase: fallo enviando reporte diario"); return false; }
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
                var json = await ClienteHttp.GetStringAsync(url);
                if (json == "null" || string.IsNullOrWhiteSpace(json)) return null;
                return JsonSerializer.Deserialize<ReporteDiario>(json);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Firebase: fallo obteniendo reporte"); return null; }
        }

        public async Task<List<DateTime>> ListarFechasConReporteAsync(int dias = 30)
        {
            var (baseUrl, secret) = await GetCredencialesAsync();
            if (string.IsNullOrEmpty(baseUrl)) return new();

            var hoy = DateTime.Now.Date;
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
                        await LimiteConsultas.WaitAsync();
                        try
                        {
                            var json = await ClienteHttp.GetStringAsync(url);
                            return (fecha, existe: json != "null" && !string.IsNullOrWhiteSpace(json));
                        }
                        finally { LimiteConsultas.Release(); }
                    }
                    catch (Exception ex) { _logger.LogWarning(ex, "Firebase: fallo listando fechas"); return (fecha, existe: false); }
                });

            var resultados = await Task.WhenAll(tasks);
            return resultados.Where(r => r.existe).Select(r => r.fecha).OrderByDescending(d => d).ToList();
        }

        private async Task<(string url, string secret)> GetCredencialesAsync()
        {
            // Intentamos leer de SecureStorage por si hay cambios manuales
            var url = await SecureStorage.Default.GetAsync("firebase_db_url");
            var secret = await SecureStorage.Default.GetAsync("firebase_db_secret");

            // Si está vacío (caso de nueva instalación), usa las integradas
            if (string.IsNullOrEmpty(url)) url = DecodeB64(B64_URL);
            if (string.IsNullOrEmpty(secret)) secret = DecodeB64(B64_SECRET);

            return (url.Trim().TrimEnd('/'), secret.Trim());
        }

        private string DecodeB64(string base64Text)
        {
            try
            {
                if (string.IsNullOrEmpty(base64Text)) return "";
                var base64EncodedBytes = Convert.FromBase64String(base64Text);
                return Encoding.UTF8.GetString(base64EncodedBytes);
            }
            catch { return ""; }
        }
    }
}
