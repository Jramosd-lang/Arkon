using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class IndicesBusquedaStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_variantes_productos_producto_id",
                table: "variantes_productos");

            migrationBuilder.DropIndex(
                name: "IX_existencias_inventario_variante_id",
                table: "existencias_inventario");

            migrationBuilder.CreateIndex(
                name: "IX_variantes_productos_producto_id_talla_color",
                table: "variantes_productos",
                columns: new[] { "producto_id", "talla", "color" });

            migrationBuilder.CreateIndex(
                name: "IX_existencias_inventario_variante_id_ubicacion_id",
                table: "existencias_inventario",
                columns: new[] { "variante_id", "ubicacion_id" });

            migrationBuilder.CreateIndex(
                name: "IX_clientes_correo",
                table: "clientes",
                column: "correo");

            migrationBuilder.CreateIndex(
                name: "IX_clientes_telefono",
                table: "clientes",
                column: "telefono");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_variantes_productos_producto_id_talla_color",
                table: "variantes_productos");

            migrationBuilder.DropIndex(
                name: "IX_existencias_inventario_variante_id_ubicacion_id",
                table: "existencias_inventario");

            migrationBuilder.DropIndex(
                name: "IX_clientes_correo",
                table: "clientes");

            migrationBuilder.DropIndex(
                name: "IX_clientes_telefono",
                table: "clientes");

            migrationBuilder.CreateIndex(
                name: "IX_variantes_productos_producto_id",
                table: "variantes_productos",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "IX_existencias_inventario_variante_id",
                table: "existencias_inventario",
                column: "variante_id");
        }
    }
}
