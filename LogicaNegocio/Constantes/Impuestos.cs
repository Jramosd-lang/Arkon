namespace LogicaNegocio.Constantes
{
    /// <summary>
    /// Constantes de impuestos. El IVA real se lee desde <c>ConfiguracionEmpresa</c> vía
    /// <c>IEmpresaService</c>; esta tasa solo es el fallback si la configuración no está disponible.
    /// </summary>
    public static class Impuestos
    {
        public const decimal IvaTasaPredeterminada = 0.19m;
    }
}
