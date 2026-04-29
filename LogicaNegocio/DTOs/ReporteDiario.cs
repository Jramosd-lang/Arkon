using System.Text.Json.Serialization;

namespace LogicaNegocio.DTOs
{
    public class ReporteDiario
    {
        [JsonPropertyName("fecha")]
        public string Fecha { get; set; } = "";

        [JsonPropertyName("nombre_empresa")]
        public string NombreEmpresa { get; set; } = "";

        // ─── Totales ───
        [JsonPropertyName("saldo_apertura")]
        public decimal SaldoApertura { get; set; }

        [JsonPropertyName("total_diario")]
        public decimal TotalDiario { get; set; }

        [JsonPropertyName("total_efectivo")]
        public decimal TotalEfectivo { get; set; }

        [JsonPropertyName("total_tarjeta")]
        public decimal TotalTarjeta { get; set; }

        [JsonPropertyName("total_otros")]
        public decimal TotalOtros { get; set; }

        /// <summary>Dinero físico que debe haber en el cajón (= efectivo).</summary>
        [JsonPropertyName("dinero_esperado_caja")]
        public decimal DineroEsperadoEnCaja { get; set; }

        /// <summary>Total en transferencias / tarjeta / no-efectivo.</summary>
        [JsonPropertyName("dinero_esperado_no_efectivo")]
        public decimal DineroEsperadoNoEfectivo { get; set; }

        [JsonPropertyName("cantidad_ordenes")]
        public int CantidadOrdenes { get; set; }

        // ─── Cierre ───
        [JsonPropertyName("hora_cierre")]
        public string HoraCierre { get; set; } = "";

        [JsonPropertyName("cerrado_por")]
        public string CerradoPor { get; set; } = "";

        [JsonPropertyName("observaciones")]
        public string Observaciones { get; set; } = "";

        // ─── Desglose por método ───
        [JsonPropertyName("desglose")]
        public Dictionary<string, decimal> Desglose { get; set; } = new();

        // ─── Productos vendidos ───
        [JsonPropertyName("productos_vendidos")]
        public List<ProductoVendidoDto> ProductosVendidos { get; set; } = new();

        // ─── Incidentes ───
        [JsonPropertyName("incidentes")]
        public List<IncidenteDto> Incidentes { get; set; } = new();
    }

    public class ProductoVendidoDto
    {
        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = "";

        [JsonPropertyName("variante")]
        public string Variante { get; set; } = "";

        [JsonPropertyName("cantidad_total")]
        public int CantidadTotal { get; set; }

        [JsonPropertyName("total_vendido")]
        public decimal TotalVendido { get; set; }
    }

    public class IncidenteDto
    {
        [JsonPropertyName("tipo")]
        public string Tipo { get; set; } = "otro";  // cobro_incorrecto | reembolso | faltante | sobrante | otro

        [JsonPropertyName("descripcion")]
        public string Descripcion { get; set; } = "";

        [JsonPropertyName("monto_afectado")]
        public decimal MontoAfectado { get; set; }
    }
}
