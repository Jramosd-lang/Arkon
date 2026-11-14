namespace LogicaNegocio.Constantes
{
    public static class MetodoPago
    {
        public const string Efectivo       = "efectivo";
        public const string Tarjeta        = "tarjeta";
        public const string Transferencia  = "transferencia";
        public const string Otro           = "otro";
    }

    public static class EstadoOrden
    {
        public const string Pendiente   = "pendiente";
        public const string EnProceso   = "en_proceso";
        public const string Completado  = "completado";
        public const string Entregado   = "entregado";
        public const string Cancelado   = "cancelado";
        public const string Convertida  = "convertida";
        public const string Expirada    = "expirada";
        public const string Cotizacion  = "cotizacion";
    }

    /// <summary>Única fuente de verdad para los cambios de estado de una orden.</summary>
    public static class FlujoEstadoOrden
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> Transiciones =
            new Dictionary<string, IReadOnlySet<string>>
            {
                [EstadoOrden.Pendiente]  = new HashSet<string> { EstadoOrden.EnProceso, EstadoOrden.Cancelado },
                [EstadoOrden.EnProceso]  = new HashSet<string> { EstadoOrden.Completado, EstadoOrden.Entregado, EstadoOrden.Cancelado },
                [EstadoOrden.Completado] = new HashSet<string> { EstadoOrden.Entregado, EstadoOrden.Cancelado },
                [EstadoOrden.Entregado]  = new HashSet<string>(),
                [EstadoOrden.Cancelado]  = new HashSet<string>(),
                [EstadoOrden.Cotizacion] = new HashSet<string> { EstadoOrden.Convertida, EstadoOrden.Expirada, EstadoOrden.Cancelado },
                [EstadoOrden.Convertida] = new HashSet<string>(),
                [EstadoOrden.Expirada]   = new HashSet<string>(),
            };

        public static bool PuedeCambiar(string? actual, string? nuevo)
            => !string.IsNullOrWhiteSpace(actual)
            && !string.IsNullOrWhiteSpace(nuevo)
            && (actual == nuevo || (Transiciones.TryGetValue(actual, out var permitidos) && permitidos.Contains(nuevo)));

        public static void ValidarCambio(string? actual, string? nuevo)
        {
            if (!PuedeCambiar(actual, nuevo))
                throw new InvalidOperationException($"Transición inválida: {actual ?? "(sin estado)"} → {nuevo ?? "(sin estado)"}.");
        }
    }

    public static class TipoOrden
    {
        public const string Venta       = "venta";
        public const string Encargo     = "encargo";
        public const string Cotizacion  = "cotizacion";
    }

    public static class Prioridad
    {
        public const string Baja   = "baja";
        public const string Normal = "normal";
        public const string Alta   = "alta";
    }

    public static class Estado
    {
        public const string Activo   = "activo";
        public const string Inactivo = "inactivo";
    }

    public static class TipoCliente
    {
        public const string Empresa    = "empresa";
        public const string Individual = "individual";
    }

    public static class TipoMovimiento
    {
        public const string Entrada = "entrada";
        public const string Salida  = "salida";
    }
}
