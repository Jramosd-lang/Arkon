using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class PagosOrden_BaseCaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pagos_orden",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    orden_trabajo_id = table.Column<int>(type: "INTEGER", nullable: false),
                    fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    monto = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    metodo_pago = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    usuario_id = table.Column<int>(type: "INTEGER", nullable: false),
                    observaciones = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagos_orden", x => x.id);
                    table.ForeignKey(
                        name: "FK_pagos_orden_ordenes_trabajo_orden_trabajo_id",
                        column: x => x.orden_trabajo_id,
                        principalTable: "ordenes_trabajo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagos_orden_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pagos_orden_orden_trabajo_id_fecha",
                table: "pagos_orden",
                columns: new[] { "orden_trabajo_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_pagos_orden_usuario_id",
                table: "pagos_orden",
                column: "usuario_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pagos_orden");
        }
    }
}
