using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categorias_productos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    descripcion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categorias_productos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "clientes",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    tipo_cliente = table.Column<string>(type: "TEXT", nullable: false),
                    primer_nombre = table.Column<string>(type: "TEXT", nullable: false),
                    segundo_nombre = table.Column<string>(type: "TEXT", nullable: true),
                    primer_apellido = table.Column<string>(type: "TEXT", nullable: false),
                    segundo_apellido = table.Column<string>(type: "TEXT", nullable: true),
                    costo_unitario = table.Column<decimal>(type: "TEXT", nullable: false),
                    tipo_referencia = table.Column<string>(type: "TEXT", nullable: true),
                    notas = table.Column<string>(type: "TEXT", nullable: true),
                    nombre_comercial = table.Column<string>(type: "TEXT", nullable: true),
                    identificacion_fiscal = table.Column<string>(type: "TEXT", nullable: true),
                    tipo_identificacion = table.Column<string>(type: "TEXT", nullable: true),
                    numero_identificacion = table.Column<string>(type: "TEXT", nullable: true),
                    correo = table.Column<string>(type: "TEXT", nullable: false),
                    telefono = table.Column<string>(type: "TEXT", nullable: false),
                    notas_internas = table.Column<string>(type: "TEXT", nullable: true),
                    descuento_porcentaje = table.Column<decimal>(type: "TEXT", nullable: true),
                    estado = table.Column<string>(type: "TEXT", nullable: false),
                    fecha_afiliacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clientes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "configuracion_empresa",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    nit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    direccion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    ciudad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    telefono = table.Column<string>(type: "TEXT", maxLength: 15, nullable: true),
                    correo = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    sitio_web = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    iva_porcentaje = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    resolucion_facturacion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    prefijo_factura = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    consecutivo_factura = table.Column<int>(type: "INTEGER", nullable: false),
                    pie_factura = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_configuracion_empresa", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "paises",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paises", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "proveedores",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    codigo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    primer_nombre = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    segundo_nombre = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    primer_apellido = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    segundo_apellido = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    nombre_comercial = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    razon_social = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    identificacion_fiscal = table.Column<string>(type: "TEXT", maxLength: 15, nullable: true),
                    tipo_identificacion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    numero_identificacion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    correo = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    telefono = table.Column<string>(type: "TEXT", maxLength: 15, nullable: false),
                    sitio_web = table.Column<string>(type: "TEXT", maxLength: 70, nullable: true),
                    notas = table.Column<string>(type: "TEXT", nullable: true),
                    calificacion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    fecha_registro = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proveedores", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "zonas_horarias",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre_iana = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zonas_horarias", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "productos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    codigo_sku = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    url_imagen = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    descripcion = table.Column<string>(type: "TEXT", nullable: true),
                    unidad_medida = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    precio_base = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    costo_estimado = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    requiere_inventario = table.Column<bool>(type: "INTEGER", nullable: false),
                    estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    punto_reordenar = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    cantidad_reordenar = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    fecha_adicion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    fecha_eliminacion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    categoria_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_productos", x => x.id);
                    table.ForeignKey(
                        name: "FK_productos_categorias_productos_categoria_id",
                        column: x => x.categoria_id,
                        principalTable: "categorias_productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "departamentos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    pais_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departamentos", x => x.id);
                    table.ForeignKey(
                        name: "FK_departamentos_paises_pais_id",
                        column: x => x.pais_id,
                        principalTable: "paises",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "variantes_productos",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    url_imagen = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    ajuste_precio = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    producto_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_variantes_productos", x => x.id);
                    table.ForeignKey(
                        name: "FK_variantes_productos_productos_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ciudades",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    zona_horaria_id = table.Column<int>(type: "INTEGER", nullable: false),
                    departamento_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ciudades", x => x.id);
                    table.ForeignKey(
                        name: "FK_ciudades_departamentos_departamento_id",
                        column: x => x.departamento_id,
                        principalTable: "departamentos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ciudades_zonas_horarias_zona_horaria_id",
                        column: x => x.zona_horaria_id,
                        principalTable: "zonas_horarias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "direcciones",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    linea_1 = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    linea_2 = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    barrio = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    indicaciones = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    ciudad_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_direcciones", x => x.id);
                    table.ForeignKey(
                        name: "FK_direcciones_ciudades_ciudad_id",
                        column: x => x.ciudad_id,
                        principalTable: "ciudades",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clientes_direcciones",
                columns: table => new
                {
                    cliente_id = table.Column<int>(type: "INTEGER", nullable: false),
                    direccion_id = table.Column<int>(type: "INTEGER", nullable: false),
                    id = table.Column<int>(type: "INTEGER", nullable: false),
                    es_principal = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clientes_direcciones", x => new { x.cliente_id, x.direccion_id });
                    table.ForeignKey(
                        name: "FK_clientes_direcciones_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_clientes_direcciones_direcciones_direccion_id",
                        column: x => x.direccion_id,
                        principalTable: "direcciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "proveedores_direcciones",
                columns: table => new
                {
                    proveedor_id = table.Column<int>(type: "INTEGER", nullable: false),
                    direccion_id = table.Column<int>(type: "INTEGER", nullable: false),
                    id = table.Column<int>(type: "INTEGER", nullable: false),
                    es_principal = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proveedores_direcciones", x => new { x.proveedor_id, x.direccion_id });
                    table.ForeignKey(
                        name: "FK_proveedores_direcciones_direcciones_direccion_id",
                        column: x => x.direccion_id,
                        principalTable: "direcciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_proveedores_direcciones_proveedores_proveedor_id",
                        column: x => x.proveedor_id,
                        principalTable: "proveedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ubicaciones",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    nombre = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    tipo_ubicacion = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    es_principal = table.Column<bool>(type: "INTEGER", nullable: false),
                    direccion_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ubicaciones", x => x.id);
                    table.ForeignKey(
                        name: "FK_ubicaciones_direcciones_direccion_id",
                        column: x => x.direccion_id,
                        principalTable: "direcciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "existencias_inventario",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    cantidad_disponible = table.Column<int>(type: "INTEGER", nullable: false),
                    cantidad_reservada = table.Column<int>(type: "INTEGER", nullable: false),
                    costo_promedio_unitario = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    stock_minimo = table.Column<int>(type: "INTEGER", nullable: true),
                    stock_maximo = table.Column<int>(type: "INTEGER", nullable: true),
                    fecha_actualizacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    variante_id = table.Column<int>(type: "INTEGER", nullable: false),
                    ubicacion_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_existencias_inventario", x => x.id);
                    table.ForeignKey(
                        name: "FK_existencias_inventario_ubicaciones_ubicacion_id",
                        column: x => x.ubicacion_id,
                        principalTable: "ubicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_existencias_inventario_variantes_productos_variante_id",
                        column: x => x.variante_id,
                        principalTable: "variantes_productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    primer_nombre = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    segundo_nombre = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    primer_apellido = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    segundo_apellido = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    correo = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    telefono = table.Column<string>(type: "TEXT", maxLength: 15, nullable: false),
                    contrasena_hash = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    rol = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    fecha_creacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ultimo_acceso = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ubicacion_asignada_id = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.id);
                    table.ForeignKey(
                        name: "FK_usuarios_ubicaciones_ubicacion_asignada_id",
                        column: x => x.ubicacion_asignada_id,
                        principalTable: "ubicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "movimientos_inventario",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    tipo_movimiento = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    costo_promedio_unitario = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    fecha_movimiento = table.Column<DateTime>(type: "TEXT", nullable: false),
                    tipo_referencia = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    observaciones = table.Column<string>(type: "TEXT", nullable: true),
                    existencia_id = table.Column<int>(type: "INTEGER", nullable: false),
                    usuario_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movimientos_inventario", x => x.id);
                    table.ForeignKey(
                        name: "FK_movimientos_inventario_existencias_inventario_existencia_id",
                        column: x => x.existencia_id,
                        principalTable: "existencias_inventario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_movimientos_inventario_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ordenes_compra",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    numero = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    fecha_creacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    fecha_estimada_recepcion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    subtotal_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    impuestos_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    gastos_envio = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    total_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    condiciones_pago = table.Column<string>(type: "TEXT", nullable: true),
                    proveedor_id = table.Column<int>(type: "INTEGER", nullable: false),
                    ubicacion_destino_id = table.Column<int>(type: "INTEGER", nullable: false),
                    usuario_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ordenes_compra", x => x.id);
                    table.ForeignKey(
                        name: "FK_ordenes_compra_proveedores_proveedor_id",
                        column: x => x.proveedor_id,
                        principalTable: "proveedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ordenes_compra_ubicaciones_ubicacion_destino_id",
                        column: x => x.ubicacion_destino_id,
                        principalTable: "ubicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ordenes_compra_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ordenes_trabajo",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    numero = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    prioridad = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    descripcion = table.Column<string>(type: "TEXT", nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    fecha_compromiso_entrega = table.Column<DateTime>(type: "TEXT", nullable: true),
                    fecha_entrega = table.Column<DateTime>(type: "TEXT", nullable: true),
                    metodo_pago = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    subtotal_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    descuento_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    anticipo_pagado = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    iva_porcentaje = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    iva_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    total_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    cliente_id = table.Column<int>(type: "INTEGER", nullable: true),
                    tipo_orden = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    usuario_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ordenes_trabajo", x => x.id);
                    table.ForeignKey(
                        name: "FK_ordenes_trabajo_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ordenes_trabajo_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "items_orden_compra",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    cantidad_ordenada = table.Column<int>(type: "INTEGER", nullable: false),
                    cantidad_recibida = table.Column<int>(type: "INTEGER", nullable: false),
                    costo_unitario = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    subtotal_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    fecha_recepcion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    orden_compra_id = table.Column<int>(type: "INTEGER", nullable: false),
                    variante_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_items_orden_compra", x => x.id);
                    table.ForeignKey(
                        name: "FK_items_orden_compra_ordenes_compra_orden_compra_id",
                        column: x => x.orden_compra_id,
                        principalTable: "ordenes_compra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_items_orden_compra_variantes_productos_variante_id",
                        column: x => x.variante_id,
                        principalTable: "variantes_productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "items_orden_trabajo",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    descripcion = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    precio_unitario = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    descuento_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    subtotal_monto = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    estado = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    producto_id = table.Column<int>(type: "INTEGER", nullable: true),
                    orden_trabajo_id = table.Column<int>(type: "INTEGER", nullable: false),
                    color = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    url_imagen_bordado = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    observaciones = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_items_orden_trabajo", x => x.id);
                    table.ForeignKey(
                        name: "FK_items_orden_trabajo_ordenes_trabajo_orden_trabajo_id",
                        column: x => x.orden_trabajo_id,
                        principalTable: "ordenes_trabajo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recepciones_compra",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    numero_lote = table.Column<int>(type: "INTEGER", nullable: false),
                    cantidad_recibida = table.Column<int>(type: "INTEGER", nullable: false),
                    costo_promedio_unitario = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    fecha_recepcion = table.Column<DateTime>(type: "TEXT", nullable: false),
                    observaciones = table.Column<string>(type: "TEXT", nullable: true),
                    item_orden_compra_id = table.Column<int>(type: "INTEGER", nullable: false),
                    usuario_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recepciones_compra", x => x.id);
                    table.ForeignKey(
                        name: "FK_recepciones_compra_items_orden_compra_item_orden_compra_id",
                        column: x => x.item_orden_compra_id,
                        principalTable: "items_orden_compra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_recepciones_compra_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ciudades_departamento_id",
                table: "ciudades",
                column: "departamento_id");

            migrationBuilder.CreateIndex(
                name: "IX_ciudades_zona_horaria_id",
                table: "ciudades",
                column: "zona_horaria_id");

            migrationBuilder.CreateIndex(
                name: "IX_clientes_direcciones_direccion_id",
                table: "clientes_direcciones",
                column: "direccion_id");

            migrationBuilder.CreateIndex(
                name: "IX_departamentos_pais_id",
                table: "departamentos",
                column: "pais_id");

            migrationBuilder.CreateIndex(
                name: "IX_direcciones_ciudad_id",
                table: "direcciones",
                column: "ciudad_id");

            migrationBuilder.CreateIndex(
                name: "IX_existencias_inventario_ubicacion_id",
                table: "existencias_inventario",
                column: "ubicacion_id");

            migrationBuilder.CreateIndex(
                name: "IX_existencias_inventario_variante_id",
                table: "existencias_inventario",
                column: "variante_id");

            migrationBuilder.CreateIndex(
                name: "IX_items_orden_compra_orden_compra_id",
                table: "items_orden_compra",
                column: "orden_compra_id");

            migrationBuilder.CreateIndex(
                name: "IX_items_orden_compra_variante_id",
                table: "items_orden_compra",
                column: "variante_id");

            migrationBuilder.CreateIndex(
                name: "IX_items_orden_trabajo_orden_trabajo_id",
                table: "items_orden_trabajo",
                column: "orden_trabajo_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimientos_inventario_existencia_id",
                table: "movimientos_inventario",
                column: "existencia_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimientos_inventario_usuario_id",
                table: "movimientos_inventario",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_compra_proveedor_id",
                table: "ordenes_compra",
                column: "proveedor_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_compra_ubicacion_destino_id",
                table: "ordenes_compra",
                column: "ubicacion_destino_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_compra_usuario_id",
                table: "ordenes_compra",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_cliente_id",
                table: "ordenes_trabajo",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_usuario_id",
                table: "ordenes_trabajo",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_productos_categoria_id",
                table: "productos",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "IX_proveedores_direcciones_direccion_id",
                table: "proveedores_direcciones",
                column: "direccion_id");

            migrationBuilder.CreateIndex(
                name: "IX_recepciones_compra_item_orden_compra_id",
                table: "recepciones_compra",
                column: "item_orden_compra_id");

            migrationBuilder.CreateIndex(
                name: "IX_recepciones_compra_usuario_id",
                table: "recepciones_compra",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_ubicaciones_direccion_id",
                table: "ubicaciones",
                column: "direccion_id");

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_ubicacion_asignada_id",
                table: "usuarios",
                column: "ubicacion_asignada_id");

            migrationBuilder.CreateIndex(
                name: "IX_variantes_productos_producto_id",
                table: "variantes_productos",
                column: "producto_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clientes_direcciones");

            migrationBuilder.DropTable(
                name: "configuracion_empresa");

            migrationBuilder.DropTable(
                name: "items_orden_trabajo");

            migrationBuilder.DropTable(
                name: "movimientos_inventario");

            migrationBuilder.DropTable(
                name: "proveedores_direcciones");

            migrationBuilder.DropTable(
                name: "recepciones_compra");

            migrationBuilder.DropTable(
                name: "ordenes_trabajo");

            migrationBuilder.DropTable(
                name: "existencias_inventario");

            migrationBuilder.DropTable(
                name: "items_orden_compra");

            migrationBuilder.DropTable(
                name: "clientes");

            migrationBuilder.DropTable(
                name: "ordenes_compra");

            migrationBuilder.DropTable(
                name: "variantes_productos");

            migrationBuilder.DropTable(
                name: "proveedores");

            migrationBuilder.DropTable(
                name: "usuarios");

            migrationBuilder.DropTable(
                name: "productos");

            migrationBuilder.DropTable(
                name: "ubicaciones");

            migrationBuilder.DropTable(
                name: "categorias_productos");

            migrationBuilder.DropTable(
                name: "direcciones");

            migrationBuilder.DropTable(
                name: "ciudades");

            migrationBuilder.DropTable(
                name: "departamentos");

            migrationBuilder.DropTable(
                name: "zonas_horarias");

            migrationBuilder.DropTable(
                name: "paises");
        }
    }
}
