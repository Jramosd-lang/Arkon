using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class UnicidadNegocio_Y_MovimientoRestrict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_movimientos_inventario_existencias_inventario_existencia_id",
                table: "movimientos_inventario");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 10,
                columns: new[] { "puede_eliminar", "rol_id", "seccion" },
                values: new object[] { true, 1, "compras" });

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 16,
                column: "seccion",
                value: "inventario");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 17,
                column: "seccion",
                value: "compras");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 18,
                column: "seccion",
                value: "pedidos");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 19,
                column: "seccion",
                value: "ventas");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 20,
                column: "seccion",
                value: "cotizaciones");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 21,
                column: "seccion",
                value: "inventario");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 22,
                column: "seccion",
                value: "clientes");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 23,
                column: "seccion",
                value: "metricas");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 24,
                column: "seccion",
                value: "caja");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 25,
                column: "seccion",
                value: "compras");

            migrationBuilder.CreateIndex(
                name: "IX_variantes_productos_codigo_variante",
                table: "variantes_productos",
                column: "codigo_variante",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_correo",
                table: "usuarios",
                column: "correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_productos_codigo_sku",
                table: "productos",
                column: "codigo_sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_numero",
                table: "ordenes_trabajo",
                column: "numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_compra_numero",
                table: "ordenes_compra",
                column: "numero",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_movimientos_inventario_existencias_inventario_existencia_id",
                table: "movimientos_inventario",
                column: "existencia_id",
                principalTable: "existencias_inventario",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_movimientos_inventario_existencias_inventario_existencia_id",
                table: "movimientos_inventario");

            migrationBuilder.DropIndex(
                name: "IX_variantes_productos_codigo_variante",
                table: "variantes_productos");

            migrationBuilder.DropIndex(
                name: "IX_usuarios_correo",
                table: "usuarios");

            migrationBuilder.DropIndex(
                name: "IX_productos_codigo_sku",
                table: "productos");

            migrationBuilder.DropIndex(
                name: "IX_ordenes_trabajo_numero",
                table: "ordenes_trabajo");

            migrationBuilder.DropIndex(
                name: "IX_ordenes_compra_numero",
                table: "ordenes_compra");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 10,
                columns: new[] { "puede_eliminar", "rol_id", "seccion" },
                values: new object[] { false, 2, "home" });

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 16,
                column: "seccion",
                value: "home");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 17,
                column: "seccion",
                value: "inventario");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 18,
                column: "seccion",
                value: "home");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 19,
                column: "seccion",
                value: "pedidos");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 20,
                column: "seccion",
                value: "ventas");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 21,
                column: "seccion",
                value: "cotizaciones");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 22,
                column: "seccion",
                value: "inventario");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 23,
                column: "seccion",
                value: "clientes");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 24,
                column: "seccion",
                value: "metricas");

            migrationBuilder.UpdateData(
                table: "permisos_rol",
                keyColumn: "id",
                keyValue: 25,
                column: "seccion",
                value: "caja");

            migrationBuilder.AddForeignKey(
                name: "FK_movimientos_inventario_existencias_inventario_existencia_id",
                table: "movimientos_inventario",
                column: "existencia_id",
                principalTable: "existencias_inventario",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
