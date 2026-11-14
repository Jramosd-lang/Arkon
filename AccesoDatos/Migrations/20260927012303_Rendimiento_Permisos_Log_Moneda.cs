using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class Rendimiento_Permisos_Log_Moneda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "simbolo_moneda",
                table: "configuracion_empresa",
                type: "TEXT",
                maxLength: 5,
                nullable: false,
                defaultValue: "$");

            migrationBuilder.CreateTable(
                name: "log_eventos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    fecha_hora = table.Column<DateTime>(type: "TEXT", nullable: false),
                    categoria = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    mensaje = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    detalle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    usuario_id = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_log_eventos", x => x.id);
                    table.ForeignKey(
                        name: "FK_log_eventos_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_pagos_orden_fecha",
                table: "pagos_orden",
                column: "fecha");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_fecha_creacion",
                table: "ordenes_trabajo",
                column: "fecha_creacion");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_tipo_orden_estado_fecha_creacion",
                table: "ordenes_trabajo",
                columns: new[] { "tipo_orden", "estado", "fecha_creacion" });

            migrationBuilder.CreateIndex(
                name: "IX_log_eventos_fecha_hora",
                table: "log_eventos",
                column: "fecha_hora");

            migrationBuilder.CreateIndex(
                name: "IX_log_eventos_usuario_id",
                table: "log_eventos",
                column: "usuario_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "log_eventos");

            migrationBuilder.DropIndex(
                name: "IX_pagos_orden_fecha",
                table: "pagos_orden");

            migrationBuilder.DropIndex(
                name: "IX_ordenes_trabajo_fecha_creacion",
                table: "ordenes_trabajo");

            migrationBuilder.DropIndex(
                name: "IX_ordenes_trabajo_tipo_orden_estado_fecha_creacion",
                table: "ordenes_trabajo");

            migrationBuilder.DropColumn(
                name: "simbolo_moneda",
                table: "configuracion_empresa");
        }
    }
}
