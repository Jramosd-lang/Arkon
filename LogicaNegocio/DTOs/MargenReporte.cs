namespace LogicaNegocio.DTOs
{
    /// <summary>Un punto de la serie de márgenes: margen del producto + margen de bordados extra.</summary>
    public class PuntoMargen
    {
        public string Etiqueta { get; set; } = "";
        public decimal MargenProducto { get; set; }
        public decimal MargenBordado { get; set; }
    }

    /// <summary>Margen por producto (para tabla/detalle del informe).</summary>
    public class MargenProductoDto
    {
        public string Producto { get; set; } = "";
        public decimal MargenProducto { get; set; }
        public decimal MargenBordado { get; set; }
        public decimal Total => MargenProducto + MargenBordado;
    }

    /// <summary>
    /// Informe de márgenes: cuánto deja de ganancia el negocio.
    /// Productos con inventario: precio − costo estimado. Bordados agregados:
    /// precio completo (ganancia neta), atribuidos al producto decorado.
    /// </summary>
    public class MargenReporte
    {
        public List<PuntoMargen> Serie { get; set; } = new();
        public List<MargenProductoDto> PorProducto { get; set; } = new();
        public decimal TotalMargenProducto { get; set; }
        public decimal TotalMargenBordado { get; set; }
        public decimal TotalMargen => TotalMargenProducto + TotalMargenBordado;
    }
}
