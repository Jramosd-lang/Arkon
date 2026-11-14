using AccesoDatos.Contexto;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations;

[DbContext(typeof(SistemaGestionContext))]
[Migration("20260927073000_IdempotenciaOrdenes")]
public partial class IdempotenciaOrdenes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "clave_operacion", table: "ordenes_trabajo", type: "TEXT", maxLength: 36, nullable: true);
        migrationBuilder.CreateIndex(name: "IX_ordenes_trabajo_clave_operacion", table: "ordenes_trabajo", column: "clave_operacion", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_ordenes_trabajo_clave_operacion", table: "ordenes_trabajo");
        migrationBuilder.DropColumn(name: "clave_operacion", table: "ordenes_trabajo");
    }
}
