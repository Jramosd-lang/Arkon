using System.Globalization;

namespace LogicaNegocio.Constantes
{
    /// <summary>
    /// Formato centralizado de montos: símbolo leído desde ConfiguracionEmpresa
    /// (no hardcodeado) y cultura colombiana fija para separadores consistentes.
    /// El símbolo se inicializa en MauiProgram al arrancar y se actualiza al guardar la empresa.
    /// </summary>
    public static class Moneda
    {
        public static readonly CultureInfo Cultura = new("es-CO");

        private static string _simbolo = "$";
        public static string Simbolo => _simbolo;

        public static void SetSimbolo(string? simbolo)
            => _simbolo = string.IsNullOrWhiteSpace(simbolo) ? "$" : simbolo.Trim();

        public static string Monto(decimal valor)
            => $"{_simbolo} {valor.ToString("N2", Cultura)}";

        /// <summary>
        /// SQLite no soporta Sum sobre decimal (se guarda como TEXT): los agregados
        /// se hacen en double y se convierten aquí, redondeados a 2 decimales.
        /// </summary>
        public static decimal DesdeDouble(double valor)
            => Math.Round((decimal)valor, 2, MidpointRounding.AwayFromZero);

        public static string MontoSinDecimales(decimal valor)
            => $"{_simbolo} {valor.ToString("N0", Cultura)}";

        public static string FechaCorta(DateTime fecha)
            => fecha.ToString("dd/MM/yyyy", Cultura);

        public static string FechaLarga(DateTime fecha)
            => fecha.ToString("dd MMM yyyy", Cultura);

        public static string FechaHora(DateTime fecha)
            => fecha.ToString("dd/MM/yyyy HH:mm", Cultura);
    }
}
