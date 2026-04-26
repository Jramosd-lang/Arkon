namespace LogicaNegocio.DTOs
{
    public class ResumenDashboard
    {
        public decimal IngresosHoy { get; set; }
        public decimal IngresosMes { get; set; }
        public int OrdenesHoy { get; set; }
        public int OrdenesMes { get; set; }
        public int ClientesActivos { get; set; }
        public int ProductosActivos { get; set; }
        public int ProductosBajoStock { get; set; }
        public int OrdenenesPendientes { get; set; }
        public int OrdenesEnProceso { get; set; }
        public int OrdenesCompletadas { get; set; }
    }

    public class PuntoSerie
    {
        public string Etiqueta { get; set; } = string.Empty;
        public decimal Valor { get; set; }
    }

    public class VentaProducto
    {
        public string Producto { get; set; } = string.Empty;
        public int CantidadVendida { get; set; }
        public decimal IngresoTotal { get; set; }
        public int NumeroOrdenes { get; set; }
    }

    public class PuntoSerieProducto
    {
        public string Etiqueta    { get; set; } = string.Empty;
        public int    Cantidad    { get; set; }
        public decimal Ingreso   { get; set; }
    }

    public class GraficasDashboard
    {
        public List<PuntoSerie> IngresosUltimos30Dias { get; set; } = new();
        public List<PuntoSerie> IngresosUltimos12Meses { get; set; } = new();
        public List<VentaProducto> TopProductos { get; set; } = new();
        public List<PuntoSerie> OrdenesPorTipo { get; set; } = new();
        public List<PuntoSerie> OrdenesPorPrioridad { get; set; } = new();
    }
}
