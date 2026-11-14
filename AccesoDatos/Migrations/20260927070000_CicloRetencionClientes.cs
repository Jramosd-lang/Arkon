using AccesoDatos.Contexto;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations;

[DbContext(typeof(SistemaGestionContext))]
[Migration("20260927070000_CicloRetencionClientes")]
public partial class CicloRetencionClientes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(name: "bloqueado_comercial", table: "clientes", type: "INTEGER", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<string>(name: "estado_tratamiento", table: "clientes", type: "TEXT", maxLength: 30, nullable: false, defaultValue: "activo");
        migrationBuilder.AddColumn<DateTime>(name: "fecha_autorizacion_datos", table: "clientes", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "fecha_inactivacion", table: "clientes", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "fecha_revision_retencion", table: "clientes", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "fecha_solicitud_supresion", table: "clientes", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "fecha_ultima_operacion", table: "clientes", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<int>(name: "inactivado_por_usuario_id", table: "clientes", type: "INTEGER", nullable: true);
        migrationBuilder.AddColumn<string>(name: "motivo_inactivacion", table: "clientes", type: "TEXT", maxLength: 300, nullable: true);
        // Adecuar registros creados antes del ciclo de retención: ya estaban
        // inactivos y deben quedar excluidos de uso comercial desde esta versión.
        migrationBuilder.Sql("""
            UPDATE clientes
            SET estado_tratamiento = 'inactivo',
                bloqueado_comercial = 1,
                fecha_inactivacion = COALESCE(fecha_inactivacion, fecha_afiliacion),
                fecha_revision_retencion = COALESCE(fecha_revision_retencion, datetime('now', '+10 years')),
                motivo_inactivacion = COALESCE(motivo_inactivacion, 'Cliente inactivo antes de implementar la política de retención.')
            WHERE estado = 'inactivo';
            """);
        migrationBuilder.CreateIndex(name: "IX_clientes_estado_primer_apellido_primer_nombre", table: "clientes", columns: new[] { "estado", "primer_apellido", "primer_nombre" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_clientes_estado_primer_apellido_primer_nombre", table: "clientes");
        foreach (var columna in new[] { "bloqueado_comercial", "estado_tratamiento", "fecha_autorizacion_datos", "fecha_inactivacion", "fecha_revision_retencion", "fecha_solicitud_supresion", "fecha_ultima_operacion", "inactivado_por_usuario_id", "motivo_inactivacion" })
            migrationBuilder.DropColumn(name: columna, table: "clientes");
    }
}
