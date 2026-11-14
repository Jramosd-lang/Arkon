using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    /// <summary>
    /// Reporte de cierre diario de caja, persistido en la base de datos local.
    /// Los campos de desglose/listas se almacenan como JSON serializado.
    /// </summary>
    [Table("reportes_diarios")]
    public class ReporteDiarioCaja
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>Día del reporte en formato "yyyy-MM-dd" (único: un cierre por día).</summary>
        [Required]
        [MaxLength(10)]
        [Column("fecha")]
        public string Fecha { get; set; } = string.Empty;

        [MaxLength(100)]
        [Column("nombre_empresa")]
        public string NombreEmpresa { get; set; } = string.Empty;

        [Column("saldo_apertura", TypeName = "numeric(12,2)")]
        public decimal SaldoApertura { get; set; }

        [Column("total_diario", TypeName = "numeric(12,2)")]
        public decimal TotalDiario { get; set; }

        [Column("total_efectivo", TypeName = "numeric(12,2)")]
        public decimal TotalEfectivo { get; set; }

        [Column("total_tarjeta", TypeName = "numeric(12,2)")]
        public decimal TotalTarjeta { get; set; }

        [Column("total_otros", TypeName = "numeric(12,2)")]
        public decimal TotalOtros { get; set; }

        [Column("dinero_esperado_caja", TypeName = "numeric(12,2)")]
        public decimal DineroEsperadoEnCaja { get; set; }

        [Column("dinero_esperado_no_efectivo", TypeName = "numeric(12,2)")]
        public decimal DineroEsperadoNoEfectivo { get; set; }

        [Column("cantidad_ordenes")]
        public int CantidadOrdenes { get; set; }

        [MaxLength(12)]
        [Column("hora_cierre")]
        public string HoraCierre { get; set; } = string.Empty;

        [MaxLength(60)]
        [Column("cerrado_por")]
        public string CerradoPor { get; set; } = string.Empty;

        [MaxLength(500)]
        [Column("observaciones")]
        public string Observaciones { get; set; } = string.Empty;

        [Column("desglose_json")]
        public string DesgloseJson { get; set; } = "{}";

        [Column("productos_vendidos_json")]
        public string ProductosVendidosJson { get; set; } = "[]";

        [Column("incidentes_json")]
        public string IncidentesJson { get; set; } = "[]";

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
