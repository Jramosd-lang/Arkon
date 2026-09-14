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

            // ─── Seed de permisos: rebuild determinista ───
            // La DB legacy (creada con EnsureCreated y un seed anterior) tiene un
            // layout distinto al del modelo actual; actualizar fila por fila chocaba
            // con el índice único (rol_id, seccion). Se reconstruye la tabla completa.
            migrationBuilder.Sql("DELETE FROM \"permisos_rol\";");

            migrationBuilder.InsertData(
                table: "permisos_rol",
                columns: new[] { "id", "rol_id", "seccion", "puede_ver", "puede_crear", "puede_editar", "puede_eliminar" },
                values: new object[,]
                {
                    { 1, 1, "home", true, true, true, true },
                    { 2, 1, "pedidos", true, true, true, true },
                    { 3, 1, "ventas", true, true, true, true },
                    { 4, 1, "cotizaciones", true, true, true, true },
                    { 5, 1, "inventario", true, true, true, true },
                    { 6, 1, "clientes", true, true, true, true },
                    { 7, 1, "metricas", true, true, true, true },
                    { 8, 1, "caja", true, true, true, true },
                    { 9, 1, "configuracion", true, true, true, true },
                    { 10, 1, "compras", true, true, true, true },
                    { 11, 2, "pedidos", true, true, true, false },
                    { 12, 2, "ventas", true, true, true, false },
                    { 13, 2, "cotizaciones", true, true, true, false },
                    { 14, 2, "clientes", true, true, true, false },
                    { 15, 2, "caja", true, true, true, false },
                    { 16, 3, "inventario", true, true, true, false },
                    { 17, 3, "compras", true, true, true, false },
                    { 18, 4, "pedidos", true, true, true, false },
                    { 19, 4, "ventas", true, true, true, false },
                    { 20, 4, "cotizaciones", true, true, true, false },
                    { 21, 4, "inventario", true, true, true, false },
                    { 22, 4, "clientes", true, true, true, false },
                    { 23, 4, "metricas", true, true, true, false },
                    { 24, 4, "caja", true, true, true, false },
                    { 25, 4, "compras", true, true, true, false }
                });

            // ─── Correos duplicados: renombrar los segundos antes del índice único ───
            // El primero (menor id) conserva el correo original; los demás quedan
            // marcados como ".duplicado.<id>" para revisión en Configuración.
            migrationBuilder.Sql(
                "UPDATE \"usuarios\" SET \"correo\" = \"correo\" || '.duplicado.' || \"id\" " +
                "WHERE \"id\" NOT IN (SELECT MIN(\"id\") FROM \"usuarios\" GROUP BY \"correo\");");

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

            // Layout del seed anterior (pre-unificación de secciones)
            migrationBuilder.Sql("DELETE FROM \"permisos_rol\";");

            migrationBuilder.InsertData(
                table: "permisos_rol",
                columns: new[] { "id", "rol_id", "seccion", "puede_ver", "puede_crear", "puede_editar", "puede_eliminar" },
                values: new object[,]
                {
                    { 1, 1, "home", true, true, true, true },
                    { 2, 1, "pedidos", true, true, true, true },
                    { 3, 1, "ventas", true, true, true, true },
                    { 4, 1, "cotizaciones", true, true, true, true },
                    { 5, 1, "inventario", true, true, true, true },
                    { 6, 1, "clientes", true, true, true, true },
                    { 7, 1, "metricas", true, true, true, true },
                    { 8, 1, "caja", true, true, true, true },
                    { 9, 1, "configuracion", true, true, true, true },
                    { 10, 2, "home", true, true, true, false },
                    { 11, 2, "pedidos", true, true, true, false },
                    { 12, 2, "ventas", true, true, true, false },
                    { 13, 2, "cotizaciones", true, true, true, false },
                    { 14, 2, "clientes", true, true, true, false },
                    { 15, 2, "caja", true, true, true, false },
                    { 16, 3, "home", true, true, true, false },
                    { 17, 3, "inventario", true, true, true, false },
                    { 18, 4, "home", true, true, true, false },
                    { 19, 4, "pedidos", true, true, true, false },
                    { 20, 4, "ventas", true, true, true, false },
                    { 21, 4, "cotizaciones", true, true, true, false },
                    { 22, 4, "inventario", true, true, true, false },
                    { 23, 4, "clientes", true, true, true, false },
                    { 24, 4, "metricas", true, true, true, false },
                    { 25, 4, "caja", true, true, true, false }
                });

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
