using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    /// <summary>
    /// Registro persistente de eventos del sistema (configuración, seguridad, backups).
    /// Alimenta el "Log de Configuración" con datos reales.
    /// </summary>
    [Table("log_eventos")]
    public class LogEvento
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("fecha_hora")]
        public DateTime FechaHora { get; set; } = DateTime.Now;

        [Required]
        [MaxLength(30)]
        [Column("categoria")]
        public string Categoria { get; set; } = "General";

        [Required]
        [MaxLength(500)]
        [Column("mensaje")]
        public string Mensaje { get; set; } = string.Empty;

        [MaxLength(100)]
        [Column("detalle")]
        public string? Detalle { get; set; }

        [Column("usuario_id")]
        public int? UsuarioId { get; set; }

        [ForeignKey(nameof(UsuarioId))]
        public Usuario? Usuario { get; set; }
    }
}
