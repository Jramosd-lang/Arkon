namespace Arkon_ONE.Services
{
    /// <summary>
    /// Exportación CSV centralizada: un solo lugar para escaping, formato numérico
    /// invariante (evita el choque del separador decimal es-CO con las comas del CSV)
    /// y escritura en la carpeta de exportaciones.
    /// </summary>
    public static class CsvExporter
    {
        private static readonly System.Globalization.CultureInfo _cultura = System.Globalization.CultureInfo.InvariantCulture;

        public static string Escapar(string? valor)
            => valor is null ? "" : "\"" + valor.Replace("\"", "\"\"") + "\"";

        public static string Num(decimal valor) => valor.ToString("F2", _cultura);

        public static string Fecha(DateTime valor) => valor.ToString("yyyy-MM-dd HH:mm", _cultura);

        public static string FechaCorta(DateTime valor) => valor.ToString("yyyy-MM-dd", _cultura);

        /// <summary>
        /// Escribe el CSV en {AppData}/exports y devuelve la ruta completa.
        /// </summary>
        public static async Task<string> GuardarAsync(
            string nombreBase,
            IEnumerable<string> encabezados,
            IEnumerable<IEnumerable<string>> filas)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(string.Join(",", encabezados.Select(Escapar)));
            foreach (var fila in filas)
                sb.AppendLine(string.Join(",", fila.Select(Escapar)));

            var dir = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"{nombreBase}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            await File.WriteAllTextAsync(ruta, sb.ToString(), System.Text.Encoding.UTF8);
            return ruta;
        }
    }
}
