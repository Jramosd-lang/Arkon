using LogicaNegocio.DTOs;
using LogicaNegocio.Interfaces;
using System.Text;
using System.Text.Json;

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
            catch
            {
                return false;
            }
        }
    }
}
