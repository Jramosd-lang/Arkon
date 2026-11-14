using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class ProveedoresProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "proveedores_productos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    proveedor_id = table.Column<int>(type: "INTEGER", nullable: false),
                    variante_id = table.Column<int>(type: "INTEGER", nullable: false),
                    precio_acordado = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    fecha_registro = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proveedores_productos", x => x.id);
                    table.ForeignKey(
                        name: "FK_proveedores_productos_proveedores_proveedor_id",
                        column: x => x.proveedor_id,
                        principalTable: "proveedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_proveedores_productos_variantes_productos_variante_id",
                        column: x => x.variante_id,
                        principalTable: "variantes_productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_proveedores_productos_proveedor_id_variante_id",
                table: "proveedores_productos",
                columns: new[] { "proveedor_id", "variante_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_proveedores_productos_variante_id",
                table: "proveedores_productos",
                column: "variante_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "proveedores_productos");
        }
    }
}
