using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entidades
{
    [Table("permisos_rol")]
    public class PermisoRol
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("rol_id")]
        public int RolId { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("seccion")]
        public string Seccion { get; set; } = string.Empty;

        [Column("puede_ver")]
        public bool PuedeVer { get; set; }

        [Column("puede_crear")]
        public bool PuedeCrear { get; set; }

        [Column("puede_editar")]
        public bool PuedeEditar { get; set; }

        [Column("puede_eliminar")]
        public bool PuedeEliminar { get; set; }

        public Rol Rol { get; set; } = null!;
    }
}
