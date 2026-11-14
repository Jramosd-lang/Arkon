using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    [Table("ordenes_trabajo")]
    public class OrdenTrabajo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("numero")]
        public string Numero { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        [Column("estado")]
        public string Estado { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        [Column("prioridad")]
        public string Prioridad { get; set; } = string.Empty;

        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; }

        [Column("fecha_compromiso_entrega")]
        public DateTime? FechaCompromisoEntrega { get; set; }

        [Column("fecha_entrega")]
        public DateTime? FechaEntrega { get; set; }

        [MaxLength(20)]
        [Column("metodo_pago")]
        public string? MetodoPago { get; set; }

        [Column("subtotal_monto", TypeName = "numeric(12,2)")]
        public decimal? SubtotalMonto { get; set; }

        [Column("descuento_monto", TypeName = "numeric(12,2)")]
        public decimal? DescuentoMonto { get; set; }

        [Column("anticipo_pagado", TypeName = "numeric(12,2)")]
        public decimal? AnticipoPagado { get; set; }

        [Column("iva_porcentaje", TypeName = "numeric(5,2)")]
        public decimal? IvaPorcentaje { get; set; }

        [Column("iva_monto", TypeName = "numeric(12,2)")]
        public decimal? IvaMonto { get; set; }

        [Column("total_monto", TypeName = "numeric(12,2)")]
        public decimal? TotalMonto { get; set; }

        [Column("cliente_id")]
        public int? ClienteId { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("tipo_orden")]
        public string TipoOrden { get; set; } = "venta";

        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        /// <summary>Identificador único de la acción de guardado; evita duplicados por doble clic o reintento.</summary>
        [MaxLength(36)]
        [Column("clave_operacion")]
        public string? ClaveOperacion { get; set; }

        // 🔥 Navegación

        public Cliente? Cliente { get; set; }

        public Usuario Usuario { get; set; } = null!;

        public ICollection<ItemOrdenTrabajo> ItemsOrdenTrabajo { get; set; }
            = new List<ItemOrdenTrabajo>();
    }
}
