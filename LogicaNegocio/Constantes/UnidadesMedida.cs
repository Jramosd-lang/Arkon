namespace LogicaNegocio.Constantes
{
    /// <summary>Lista única de unidades de medida para productos, compartida por
    /// CrearProducto y Configuración (evita listas divergentes entre formularios).</summary>
    public static class UnidadesMedida
    {
        public static readonly string[] Todas =
        {
            "unidad", "servicio", "hora", "metro", "kilo", "gramo",
            "litro", "caja", "par", "rollo", "paquete"
        };
    }
}
