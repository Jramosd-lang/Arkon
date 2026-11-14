using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    /// <summary>
    /// Catálogo de productos que ofrece un proveedor (por variante).
    /// Un proveedor no puede existir sin al menos un producto en su catálogo
    /// (validado en servicio); las OC solo pueden pedir variantes de este catálogo.
    /// </summary>
    [Table("proveedores_productos")]
    public class ProveedorProducto
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("proveedor_id")]
        public int ProveedorId { get; set; }

        [Column("variante_id")]
        public int VarianteProductoId { get; set; }

        /// <summary>Precio pactado con el proveedor para esta variante (opcional).</summary>
        [Column("precio_acordado", TypeName = "numeric(12,2)")]
        public decimal? PrecioAcordado { get; set; }

        [Column("fecha_registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        // Navegación

        public Proveedor Proveedor { get; set; } = null!;

        public VarianteProducto Variante { get; set; } = null!;
    }
}
