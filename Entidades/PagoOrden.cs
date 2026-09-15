using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    /// <summary>
    /// Un cobro real de dinero asociado a una orden: anticipo inicial, abonos o
    /// pago del saldo al entregar. La caja del día se calcula sobre esta tabla
    /// (base efectivo), no sobre órdenes.
    /// </summary>
    [Table("pagos_orden")]
    public class PagoOrden
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("orden_trabajo_id")]
        public int OrdenTrabajoId { get; set; }

        [ForeignKey(nameof(OrdenTrabajoId))]
        public OrdenTrabajo? Orden { get; set; }

        [Column("fecha")]
        public DateTime Fecha { get; set; }

        [Column("monto", TypeName = "numeric(12,2)")]
        public decimal Monto { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("metodo_pago")]
        public string MetodoPago { get; set; } = "efectivo";

        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [ForeignKey(nameof(UsuarioId))]
        public Usuario? Usuario { get; set; }

        [MaxLength(300)]
        [Column("observaciones")]
        public string? Observaciones { get; set; }
    }
}


