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
