using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    [Table("items_orden_trabajo")]
    public class ItemOrdenTrabajo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("descripcion")]
        public string Descripcion { get; set; } = string.Empty;

        [Column("cantidad")]
        public int Cantidad { get; set; }

        [Column("precio_unitario", TypeName = "numeric(12,2)")]
        public decimal PrecioUnitario { get; set; }

        [Column("descuento_monto", TypeName = "numeric(12,2)")]
        public decimal? DescuentoMonto { get; set; }

        [Column("subtotal_monto", TypeName = "numeric(12,2)")]
        public decimal? SubtotalMonto { get; set; }

        [Required]
        [MaxLength(30)]
        [Column("estado")]
        public string Estado { get; set; } = string.Empty;

        [Column("producto_id")]
        public int? ProductoId { get; set; }

        [Column("variante_producto_id")]
        public int? VarianteProductoId { get; set; }

        [Column("orden_trabajo_id")]
        public int OrdenTrabajoId { get; set; }

        [MaxLength(30)]
        [Column("talla")]
        public string? Talla { get; set; }

        [MaxLength(30)]
        [Column("color")]
        public string? Color { get; set; }

        [MaxLength(500)]
        [Column("url_imagen_bordado")]
        public string? UrlImagenBordado { get; set; }

        [MaxLength(500)]
        [Column("observaciones")]
        public string? Observaciones { get; set; }

        /// <summary>
        /// Cargo de servicio (bordado agregado a un producto): no descuenta stock
        /// y su precio completo es margen. Lleva ProductoId del producto decorado
        /// para atribuir la ganancia de bordados en los informes.
        /// </summary>
        [Column("es_servicio")]
        public bool EsServicio { get; set; }

        // 🔥 Navegación

        public OrdenTrabajo OrdenTrabajo { get; set; } = null!;
    }
}