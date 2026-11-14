using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class ReportesDiariosBD : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reportes_diarios",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    fecha = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    nombre_empresa = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    saldo_apertura = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total_diario = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total_efectivo = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total_tarjeta = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total_otros = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    dinero_esperado_caja = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    dinero_esperado_no_efectivo = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    cantidad_ordenes = table.Column<int>(type: "INTEGER", nullable: false),
                    hora_cierre = table.Column<string>(type: "TEXT", maxLength: 12, nullable: false),
                    cerrado_por = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    observaciones = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    desglose_json = table.Column<string>(type: "TEXT", nullable: false),
                    productos_vendidos_json = table.Column<string>(type: "TEXT", nullable: false),
                    incidentes_json = table.Column<string>(type: "TEXT", nullable: false),
                    fecha_creacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reportes_diarios", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_reportes_diarios_fecha",
                table: "reportes_diarios",
                column: "fecha",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reportes_diarios");
        }
    }
}
