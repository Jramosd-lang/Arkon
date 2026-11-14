using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    [Table("colores_productos")]
    public class ColorProducto
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("producto_id")]
        public int ProductoId { get; set; }

        [Required]
        [MaxLength(30)]
        [Column("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [MaxLength(4)]
        [Column("codigo_abreviado")]
        public string CodigoAbreviado { get; set; } = string.Empty;

        [Column("orden_presentacion")]
        public int OrdenPresentacion { get; set; }

        public Producto Producto { get; set; } = null!;
    }
}
