using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    /// <summary>
    /// Insumo del negocio (hilos, entretela, telas, etc.). Se compra por una unidad
    /// de medida (unidad, gramo, kilo, litro, metro...) y el precio por unidad se
    /// registra en cada compra (puede variar entre compras).
    /// </summary>
    [Table("insumos")]
    public class Insumo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [MaxLength(60)]
        [Column("nombre")]
        public string Nombre { get; set; } = string.Empty;

        /// <summary>unidad | gramo | kilo | litro | metro | caja | paquete</summary>
        [Required]
        [MaxLength(20)]
        [Column("unidad")]
        public string Unidad { get; set; } = "unidad";

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("fecha_registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// Compra de un insumo: cantidad expresada en la unidad del insumo y el precio
    /// por unidad pagado en ESA compra (el precio puede cambiar entre compras).
    /// </summary>
    [Table("compras_insumos")]
    public class CompraInsumo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("insumo_id")]
        public int InsumoId { get; set; }

        public Insumo Insumo { get; set; } = null!;

        [Column("fecha")]
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Column("cantidad", TypeName = "numeric(12,2)")]
        public decimal Cantidad { get; set; }

        [Column("precio_unitario", TypeName = "numeric(12,2)")]
        public decimal PrecioUnitario { get; set; }

        [Column("total", TypeName = "numeric(12,2)")]
        public decimal Total { get; set; }

        [MaxLength(200)]
        [Column("observaciones")]
        public string? Observaciones { get; set; }
    }
}
