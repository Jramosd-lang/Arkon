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
}
