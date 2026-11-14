using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogoVariantes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "catalogo_colores",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    codigo_corto = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    orden = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalogo_colores", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "catalogo_tallas",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    codigo_corto = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    orden = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalogo_tallas", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "catalogo_colores",
                columns: new[] { "id", "activo", "codigo_corto", "nombre", "orden" },
                values: new object[,]
                {
                    { 1, true, "BL", "Blanco", 1 },
                    { 2, true, "NE", "Negro", 2 },
                    { 3, true, "AZ", "Azul", 3 },
                    { 4, true, "RO", "Rojo", 4 },
                    { 5, true, "VE", "Verde", 5 },
                    { 6, true, "GR", "Gris", 6 },
                    { 7, true, "AM", "Amarillo", 7 },
                    { 8, true, "NA", "Naranja", 8 },
                    { 9, true, "MO", "Morado", 9 },
                    { 10, true, "RS", "Rosado", 10 },
                    { 11, true, "1AZ", "Azul Marino", 11 },
                    { 12, true, "CA", "Café", 12 }
                });

            migrationBuilder.InsertData(
                table: "catalogo_tallas",
                columns: new[] { "id", "activo", "codigo_corto", "nombre", "orden" },
                values: new object[,]
                {
                    { 1, true, "XS", "XS", 1 },
                    { 2, true, "S", "S", 2 },
                    { 3, true, "M", "M", 3 },
                    { 4, true, "L", "L", 4 },
                    { 5, true, "XL", "XL", 5 },
                    { 6, true, "2X", "XXL", 6 },
                    { 7, true, "3X", "XXXL", 7 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalogo_colores");

            migrationBuilder.DropTable(
                name: "catalogo_tallas");
        }
    }
}
