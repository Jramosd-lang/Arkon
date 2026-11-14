using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class AddVariantesRolesSKU : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "rol",
                table: "usuarios");

            migrationBuilder.AddColumn<string>(
                name: "codigo_variante",
                table: "variantes_productos",
                type: "TEXT",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "color",
                table: "variantes_productos",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "talla",
                table: "variantes_productos",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "rol_id",
                table: "usuarios",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "colores_productos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    producto_id = table.Column<int>(type: "INTEGER", nullable: false),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    codigo_abreviado = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    orden_presentacion = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_colores_productos", x => x.id);
                    table.ForeignKey(
                        name: "FK_colores_productos_productos_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    descripcion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    activo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tallas_productos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    producto_id = table.Column<int>(type: "INTEGER", nullable: false),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    codigo_abreviado = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    orden_presentacion = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tallas_productos", x => x.id);
                    table.ForeignKey(
                        name: "FK_tallas_productos_productos_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "permisos_rol",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    rol_id = table.Column<int>(type: "INTEGER", nullable: false),
                    seccion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    puede_ver = table.Column<bool>(type: "INTEGER", nullable: false),
                    puede_crear = table.Column<bool>(type: "INTEGER", nullable: false),
                    puede_editar = table.Column<bool>(type: "INTEGER", nullable: false),
                    puede_eliminar = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permisos_rol", x => x.id);
                    table.ForeignKey(
                        name: "FK_permisos_rol_roles_rol_id",
                        column: x => x.rol_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "id", "activo", "descripcion", "nombre" },
                values: new object[,]
                {
                    { 1, true, "Acceso completo a todas las secciones", "Administrador" },
                    { 2, true, "Pedidos, Clientes y Caja", "Vendedor" },
                    { 3, true, "Gestión de inventario", "Almacenero" },
                    { 4, true, "Acceso general sin Configuración", "Gerente" }
                });

            migrationBuilder.InsertData(
                table: "permisos_rol",
                columns: new[] { "id", "puede_crear", "puede_editar", "puede_eliminar", "puede_ver", "rol_id", "seccion" },
                values: new object[,]
                {
                    { 1, true, true, true, true, 1, "home" },
                    { 2, true, true, true, true, 1, "pedidos" },
                    { 3, true, true, true, true, 1, "ventas" },
                    { 4, true, true, true, true, 1, "cotizaciones" },
                    { 5, true, true, true, true, 1, "inventario" },
                    { 6, true, true, true, true, 1, "clientes" },
                    { 7, true, true, true, true, 1, "metricas" },
                    { 8, true, true, true, true, 1, "caja" },
                    { 9, true, true, true, true, 1, "configuracion" },
                    { 10, true, true, false, true, 2, "home" },
                    { 11, true, true, false, true, 2, "pedidos" },
                    { 12, true, true, false, true, 2, "ventas" },
                    { 13, true, true, false, true, 2, "cotizaciones" },
                    { 14, true, true, false, true, 2, "clientes" },
                    { 15, true, true, false, true, 2, "caja" },
                    { 16, true, true, false, true, 3, "home" },
                    { 17, true, true, false, true, 3, "inventario" },
                    { 18, true, true, false, true, 4, "home" },
                    { 19, true, true, false, true, 4, "pedidos" },
                    { 20, true, true, false, true, 4, "ventas" },
                    { 21, true, true, false, true, 4, "cotizaciones" },
                    { 22, true, true, false, true, 4, "inventario" },
                    { 23, true, true, false, true, 4, "clientes" },
                    { 24, true, true, false, true, 4, "metricas" },
                    { 25, true, true, false, true, 4, "caja" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_rol_id",
                table: "usuarios",
                column: "rol_id");

            migrationBuilder.CreateIndex(
                name: "IX_colores_productos_producto_id",
                table: "colores_productos",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "IX_permisos_rol_rol_id_seccion",
                table: "permisos_rol",
                columns: new[] { "rol_id", "seccion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tallas_productos_producto_id",
                table: "tallas_productos",
                column: "producto_id");

            migrationBuilder.AddForeignKey(
                name: "FK_usuarios_roles_rol_id",
                table: "usuarios",
                column: "rol_id",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_usuarios_roles_rol_id",
                table: "usuarios");

            migrationBuilder.DropTable(
                name: "colores_productos");

            migrationBuilder.DropTable(
                name: "permisos_rol");

            migrationBuilder.DropTable(
                name: "tallas_productos");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropIndex(
                name: "IX_usuarios_rol_id",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "codigo_variante",
                table: "variantes_productos");

            migrationBuilder.DropColumn(
                name: "color",
                table: "variantes_productos");

            migrationBuilder.DropColumn(
                name: "talla",
                table: "variantes_productos");

            migrationBuilder.DropColumn(
                name: "rol_id",
                table: "usuarios");

            migrationBuilder.AddColumn<string>(
                name: "rol",
                table: "usuarios",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }
    }
}
