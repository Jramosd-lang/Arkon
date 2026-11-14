using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class Gastos_Bordados_TallaNoAplica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "es_servicio",
                table: "items_orden_trabajo",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "insumos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    unidad = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    fecha_registro = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_insumos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "compras_insumos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    insumo_id = table.Column<int>(type: "INTEGER", nullable: false),
                    fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    cantidad = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    precio_unitario = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    observaciones = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compras_insumos", x => x.id);
                    table.ForeignKey(
                        name: "FK_compras_insumos_insumos_insumo_id",
                        column: x => x.insumo_id,
                        principalTable: "insumos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "catalogo_tallas",
                columns: new[] { "id", "activo", "codigo_corto", "nombre", "orden" },
                values: new object[] { 8, true, "NA", "No aplica", 8 });

            migrationBuilder.CreateIndex(
                name: "IX_compras_insumos_fecha",
                table: "compras_insumos",
                column: "fecha");

            migrationBuilder.CreateIndex(
                name: "IX_compras_insumos_insumo_id",
                table: "compras_insumos",
                column: "insumo_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compras_insumos");

            migrationBuilder.DropTable(
                name: "insumos");

            migrationBuilder.DeleteData(
                table: "catalogo_tallas",
                keyColumn: "id",
                keyValue: 8);

            migrationBuilder.DropColumn(
                name: "es_servicio",
                table: "items_orden_trabajo");
        }
    }
}
