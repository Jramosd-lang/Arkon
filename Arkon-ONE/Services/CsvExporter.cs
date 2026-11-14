namespace Arkon_ONE.Services
{
    /// <summary>
    /// Exportación CSV centralizada: un solo lugar para escaping y formato.
    /// Usa separador ";" y decimal "," (es-CO): es el formato que Excel en
    /// español de Colombia abre correctamente por defecto. Con separador "," +
    /// punto decimal las columnas salían pegadas y los números rotos.
    /// </summary>
    public static class CsvExporter
    {
        private static readonly System.Globalization.CultureInfo _cultura = new("es-CO");

        private const string Separador = ";";

        public static string Escapar(string? valor)
            => valor is null ? "" : "\"" + valor.Replace("\"", "\"\"") + "\"";

        public static string Num(decimal valor) => valor.ToString("F2", _cultura);

        public static string Fecha(DateTime valor) => valor.ToString("yyyy-MM-dd HH:mm", _cultura);

        public static string FechaCorta(DateTime valor) => valor.ToString("yyyy-MM-dd", _cultura);

        /// <summary>
        /// Construye el contenido CSV completo (encabezados + filas) para entregarlo
        /// al diálogo de guardado (ServicioArchivos).
        /// </summary>
        public static string ConstruirCsv(
            IEnumerable<string> encabezados,
            IEnumerable<IEnumerable<string>> filas)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(string.Join(Separador, encabezados.Select(Escapar)));
            foreach (var fila in filas)
                sb.AppendLine(string.Join(Separador, fila.Select(Escapar)));
            return sb.ToString();
        }

        public static async Task EscribirFilaAsync(StreamWriter escritor, IEnumerable<string> fila)
            => await escritor.WriteLineAsync(string.Join(Separador, fila.Select(Escapar)));
    }
}
