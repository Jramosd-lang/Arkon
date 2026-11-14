using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    [Table("configuracion_empresa")]
    public class ConfiguracionEmpresa
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Column("nombre")]
        public string Nombre { get; set; } = "Arkon ONE";

        [MaxLength(20)]
        [Column("nit")]
        public string? Nit { get; set; }

        [MaxLength(200)]
        [Column("direccion")]
        public string? Direccion { get; set; }

        [MaxLength(50)]
        [Column("ciudad")]
        public string? Ciudad { get; set; }

        [MaxLength(15)]
        [Column("telefono")]
        public string? Telefono { get; set; }

        [MaxLength(254)]
        [Column("correo")]
        public string? Correo { get; set; }

        [MaxLength(500)]
        [Column("sitio_web")]
        public string? SitioWeb { get; set; }

        [Column("iva_porcentaje", TypeName = "numeric(5,2)")]
        public decimal IvaPorcentaje { get; set; } = 19m;

        [MaxLength(100)]
        [Column("resolucion_facturacion")]
        public string? ResolucionFacturacion { get; set; }

        [MaxLength(50)]
        [Column("prefijo_factura")]
        public string? PrefijoFactura { get; set; }

        [Column("consecutivo_factura")]
        public int ConsecutivoFactura { get; set; } = 0;

        [MaxLength(500)]
        [Column("pie_factura")]
        public string? PieFactura { get; set; }

        /// <summary>Símbolo de moneda mostrado en toda la UI (ej. "$").</summary>
        [MaxLength(5)]
        [Column("simbolo_moneda")]
        public string SimboloMoneda { get; set; } = "$";

        /// <summary>Ancho de papel del ticket térmico en mm (80 = estándar, 58 = mini).</summary>
        [Column("ticket_ancho_mm")]
        public int TicketAnchoMm { get; set; } = 80;
    }
}
