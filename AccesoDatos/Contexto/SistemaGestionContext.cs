using Microsoft.EntityFrameworkCore;
using Entidades;

namespace AccesoDatos.Contexto
{
    public class SistemaGestionContext : DbContext
    {
        public SistemaGestionContext(DbContextOptions<SistemaGestionContext> options)
            : base(options)
        {
        }

        public DbSet<CatalogoTalla> CatalogoTallas { get; set; }
        public DbSet<CatalogoColor> CatalogoColores { get; set; }
        public DbSet<CategoriaProducto> CategoriasProductos { get; set; }
        public DbSet<Ciudad> Ciudades { get; set; }
        public DbSet<ColorProducto> ColoresProductos { get; set; }
        public DbSet<TallaProducto> TallasProductos { get; set; }
        public DbSet<Rol> Roles { get; set; }
        public DbSet<PermisoRol> PermisosRol { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<ClienteDireccion> ClientesDirecciones { get; set; }
        public DbSet<Departamento> Departamentos { get; set; }
        public DbSet<Direccion> Direcciones { get; set; }
        public DbSet<ExistenciaInventario> ExistenciasInventario { get; set; }
        public DbSet<ItemOrdenCompra> ItemsOrdenCompra { get; set; }
        public DbSet<ItemOrdenTrabajo> ItemsOrdenTrabajo { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<OrdenCompra> OrdenesCompra { get; set; }
        public DbSet<OrdenTrabajo> OrdenesTrabajo { get; set; }
        public DbSet<Pais> Paises { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<ProveedorDireccion> ProveedoresDirecciones { get; set; }
        public DbSet<RecepcionCompra> RecepcionesCompra { get; set; }
        public DbSet<Ubicacion> Ubicaciones { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<VarianteProducto> VariantesProductos { get; set; }
        public DbSet<ZonaHoraria> ZonasHorarias { get; set; }
        public DbSet<ConfiguracionEmpresa> ConfiguracionEmpresa { get; set; }
        public DbSet<PagoOrden> PagosOrden { get; set; }
        public DbSet<LogEvento> LogEventos { get; set; }
        public DbSet<ProveedorProducto> ProveedoresProductos { get; set; }
        public DbSet<ReporteDiarioCaja> ReportesDiarios { get; set; }
        public DbSet<Insumo> Insumos { get; set; }
        public DbSet<CompraInsumo> ComprasInsumos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Claves compuestas para tablas de unión
            modelBuilder.Entity<ClienteDireccion>()
                .HasKey(cd => new { cd.ClienteId, cd.DireccionId });

            modelBuilder.Entity<ProveedorDireccion>()
                .HasKey(pd => new { pd.ProveedorId, pd.DireccionId });

            // ClienteDireccion relaciones
            modelBuilder.Entity<ClienteDireccion>()
                .HasOne(cd => cd.Cliente)
                .WithMany(c => c.ClientesDirecciones)
                .HasForeignKey(cd => cd.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Búsqueda operacional y archivo administrativo de clientes.
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => new { c.Estado, c.PrimerApellido, c.PrimerNombre });
            // La unicidad de teléfono/correo se valida en el servicio; estos
            // índices evitan escanear toda la tabla en cada alta o edición.
            modelBuilder.Entity<Cliente>().HasIndex(c => c.Telefono);
            modelBuilder.Entity<Cliente>().HasIndex(c => c.Correo);

            modelBuilder.Entity<ClienteDireccion>()
                .HasOne(cd => cd.Direccion)
                .WithMany(d => d.ClientesDirecciones)
                .HasForeignKey(cd => cd.DireccionId)
                .OnDelete(DeleteBehavior.Cascade);

            // ProveedorDireccion relaciones
            modelBuilder.Entity<ProveedorDireccion>()
                .HasOne(pd => pd.Proveedor)
                .WithMany(p => p.ProveedoresDirecciones)
                .HasForeignKey(pd => pd.ProveedorId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProveedorDireccion>()
                .HasOne(pd => pd.Direccion)
                .WithMany(d => d.ProveedoresDirecciones)
                .HasForeignKey(pd => pd.DireccionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Producto → Categoria
            modelBuilder.Entity<Producto>()
                .HasOne(p => p.Categoria)
                .WithMany()
                .HasForeignKey(p => p.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            // VarianteProducto → Producto
            modelBuilder.Entity<VarianteProducto>()
                .HasOne(v => v.Producto)
                .WithMany(p => p.Variantes)
                .HasForeignKey(v => v.ProductoId)
                .OnDelete(DeleteBehavior.Cascade);

            // Evita duplicar la misma talla/color dentro de un producto.
            modelBuilder.Entity<VarianteProducto>()
                .HasIndex(v => new { v.ProductoId, v.Talla, v.Color });

            // ExistenciaInventario relaciones
            modelBuilder.Entity<ExistenciaInventario>()
                .HasOne(e => e.Variante)
                .WithMany(v => v.ExistenciasInventario)
                .HasForeignKey(e => e.VarianteId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExistenciaInventario>()
                .HasOne(e => e.Ubicacion)
                .WithMany(u => u.ExistenciasInventario)
                .HasForeignKey(e => e.UbicacionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Una fila de existencia por variante y sede (el stock se suma por fila).
            modelBuilder.Entity<ExistenciaInventario>()
                .HasIndex(e => new { e.VarianteId, e.UbicacionId });

            // MovimientoInventario relaciones
            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Existencia)
                .WithMany(e => e.MovimientosInventario)
                .HasForeignKey(m => m.ExistenciaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Usuario)
                .WithMany(u => u.MovimientosInventario)
                .HasForeignKey(m => m.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // OrdenTrabajo relaciones
            modelBuilder.Entity<OrdenTrabajo>()
                .HasOne(o => o.Cliente)
                .WithMany(c => c.OrdenesTrabajo)
                .HasForeignKey(o => o.ClienteId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<OrdenTrabajo>()
                .HasOne(o => o.Usuario)
                .WithMany(u => u.OrdenesTrabajo)
                .HasForeignKey(o => o.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // ItemOrdenTrabajo → OrdenTrabajo
            modelBuilder.Entity<ItemOrdenTrabajo>()
                .HasOne(i => i.OrdenTrabajo)
                .WithMany(o => o.ItemsOrdenTrabajo)
                .HasForeignKey(i => i.OrdenTrabajoId)
                .OnDelete(DeleteBehavior.Cascade);

            // OrdenCompra relaciones
            modelBuilder.Entity<OrdenCompra>()
                .HasOne(o => o.Proveedor)
                .WithMany(p => p.OrdenesCompra)
                .HasForeignKey(o => o.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrdenCompra>()
                .HasOne(o => o.UbicacionDestino)
                .WithMany(u => u.OrdenesCompraDestino)
                .HasForeignKey(o => o.UbicacionDestinoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrdenCompra>()
                .HasOne(o => o.Usuario)
                .WithMany(u => u.OrdenesCompra)
                .HasForeignKey(o => o.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // ItemOrdenCompra relaciones
            modelBuilder.Entity<ItemOrdenCompra>()
                .HasOne(i => i.OrdenCompra)
                .WithMany(o => o.ItemsOrdenCompra)
                .HasForeignKey(i => i.OrdenCompraId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ItemOrdenCompra>()
                .HasOne(i => i.Variante)
                .WithMany(v => v.ItemsOrdenCompra)
                .HasForeignKey(i => i.VarianteId)
                .OnDelete(DeleteBehavior.Restrict);

            // RecepcionCompra relaciones
            modelBuilder.Entity<RecepcionCompra>()
                .HasOne(r => r.ItemOrdenCompra)
                .WithMany(i => i.RecepcionesCompra)
                .HasForeignKey(r => r.ItemOrdenCompraId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RecepcionCompra>()
                .HasOne(r => r.Usuario)
                .WithMany(u => u.RecepcionesCompra)
                .HasForeignKey(r => r.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // ProveedorProducto (catálogo de productos por proveedor)
            modelBuilder.Entity<ProveedorProducto>()
                .HasOne(pp => pp.Proveedor)
                .WithMany()
                .HasForeignKey(pp => pp.ProveedorId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProveedorProducto>()
                .HasOne(pp => pp.Variante)
                .WithMany()
                .HasForeignKey(pp => pp.VarianteProductoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProveedorProducto>()
                .HasIndex(pp => new { pp.ProveedorId, pp.VarianteProductoId })
                .IsUnique();

            // Un solo reporte de cierre por día
            modelBuilder.Entity<ReporteDiarioCaja>()
                .HasIndex(r => r.Fecha)
                .IsUnique();

            // Insumos y compras de insumos (gastos)
            modelBuilder.Entity<CompraInsumo>()
                .HasOne(c => c.Insumo)
                .WithMany()
                .HasForeignKey(c => c.InsumoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CompraInsumo>()
                .HasIndex(c => c.Fecha);

            // Ubicacion → Direccion
            modelBuilder.Entity<Ubicacion>()
                .HasOne(u => u.Direccion)
                .WithMany(d => d.Ubicaciones)
                .HasForeignKey(u => u.DireccionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Usuario → Ubicacion (nullable)
            modelBuilder.Entity<Usuario>()
                .HasOne(u => u.UbicacionAsignada)
                .WithMany(ub => ub.Usuarios)
                .HasForeignKey(u => u.UbicacionAsignadaId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // Usuario → Rol
            modelBuilder.Entity<Usuario>()
                .HasOne(u => u.Rol)
                .WithMany(r => r.Usuarios)
                .HasForeignKey(u => u.RolId)
                .OnDelete(DeleteBehavior.Restrict);

            // Direccion → Ciudad
            modelBuilder.Entity<Direccion>()
                .HasOne(d => d.Ciudad)
                .WithMany()
                .HasForeignKey(d => d.CiudadId)
                .OnDelete(DeleteBehavior.Restrict);

            // TallaProducto → Producto
            modelBuilder.Entity<TallaProducto>()
                .HasOne(t => t.Producto)
                .WithMany(p => p.Tallas)
                .HasForeignKey(t => t.ProductoId)
                .OnDelete(DeleteBehavior.Cascade);

            // ColorProducto → Producto
            modelBuilder.Entity<ColorProducto>()
                .HasOne(c => c.Producto)
                .WithMany(p => p.Colores)
                .HasForeignKey(c => c.ProductoId)
                .OnDelete(DeleteBehavior.Cascade);

            // PermisoRol → Rol
            modelBuilder.Entity<PermisoRol>()
                .HasOne(p => p.Rol)
                .WithMany(r => r.Permisos)
                .HasForeignKey(p => p.RolId)
                .OnDelete(DeleteBehavior.Cascade);

            // Índice único (RolId, Seccion)
            modelBuilder.Entity<PermisoRol>()
                .HasIndex(p => new { p.RolId, p.Seccion })
                .IsUnique();

            // Índices únicos para claves de negocio
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Correo)
                .IsUnique();

            modelBuilder.Entity<Producto>()
                .HasIndex(p => p.CodigoSku)
                .IsUnique();

            modelBuilder.Entity<VarianteProducto>()
                .HasIndex(v => v.CodigoVariante)
                .IsUnique();

            modelBuilder.Entity<OrdenTrabajo>()
                .HasIndex(o => o.Numero)
                .IsUnique();

            modelBuilder.Entity<OrdenTrabajo>()
                .HasIndex(o => o.ClaveOperacion)
                .IsUnique();

            // Filtros y ordenamientos calientes de Ventas/Home/Métricas/Dashboard
            modelBuilder.Entity<OrdenTrabajo>()
                .HasIndex(o => o.FechaCreacion);

            modelBuilder.Entity<OrdenTrabajo>()
                .HasIndex(o => new { o.TipoOrden, o.Estado, o.FechaCreacion });

            modelBuilder.Entity<OrdenCompra>()
                .HasIndex(o => o.Numero)
                .IsUnique();

            // PagosOrden — los cobros nunca desaparecen con la orden (base efectivo)
            modelBuilder.Entity<PagoOrden>()
                .HasOne(p => p.Orden)
                .WithMany()
                .HasForeignKey(p => p.OrdenTrabajoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PagoOrden>()
                .HasOne(p => p.Usuario)
                .WithMany()
                .HasForeignKey(p => p.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PagoOrden>()
                .HasIndex(p => new { p.OrdenTrabajoId, p.Fecha });

            // Caja filtra pagos solo por rango de fecha
            modelBuilder.Entity<PagoOrden>()
                .HasIndex(p => p.Fecha);

            // Log de eventos del sistema
            modelBuilder.Entity<LogEvento>()
                .HasIndex(l => l.FechaHora);

            // ─── Seed: Catálogo tallas ───
            modelBuilder.Entity<CatalogoTalla>().HasData(
                new CatalogoTalla { Id = 1, Nombre = "XS",   CodigoCorto = "XS", Orden = 1, Activo = true },
                new CatalogoTalla { Id = 2, Nombre = "S",    CodigoCorto = "S",  Orden = 2, Activo = true },
                new CatalogoTalla { Id = 3, Nombre = "M",    CodigoCorto = "M",  Orden = 3, Activo = true },
                new CatalogoTalla { Id = 4, Nombre = "L",    CodigoCorto = "L",  Orden = 4, Activo = true },
                new CatalogoTalla { Id = 5, Nombre = "XL",   CodigoCorto = "XL", Orden = 5, Activo = true },
                new CatalogoTalla { Id = 6, Nombre = "XXL",  CodigoCorto = "2X", Orden = 6, Activo = true },
                new CatalogoTalla { Id = 7, Nombre = "XXXL", CodigoCorto = "3X", Orden = 7, Activo = true },
                new CatalogoTalla { Id = 8, Nombre = "No aplica", CodigoCorto = "NA", Orden = 8, Activo = true }
            );

            // ─── Seed: Catálogo colores ───
            modelBuilder.Entity<CatalogoColor>().HasData(
                new CatalogoColor { Id = 1, Nombre = "Blanco",       CodigoCorto = "BL", Orden = 1, Activo = true },
                new CatalogoColor { Id = 2, Nombre = "Negro",        CodigoCorto = "NE", Orden = 2, Activo = true },
                new CatalogoColor { Id = 3, Nombre = "Azul",         CodigoCorto = "AZ", Orden = 3, Activo = true },
                new CatalogoColor { Id = 4, Nombre = "Rojo",         CodigoCorto = "RO", Orden = 4, Activo = true },
                new CatalogoColor { Id = 5, Nombre = "Verde",        CodigoCorto = "VE", Orden = 5, Activo = true },
                new CatalogoColor { Id = 6, Nombre = "Gris",         CodigoCorto = "GR", Orden = 6, Activo = true },
                new CatalogoColor { Id = 7, Nombre = "Amarillo",     CodigoCorto = "AM", Orden = 7,  Activo = true },
                new CatalogoColor { Id = 8, Nombre = "Naranja",      CodigoCorto = "NA", Orden = 8,  Activo = true },
                new CatalogoColor { Id = 9, Nombre = "Morado",       CodigoCorto = "MO", Orden = 9,  Activo = true },
                new CatalogoColor { Id = 10, Nombre = "Rosado",      CodigoCorto = "RS", Orden = 10, Activo = true },
                new CatalogoColor { Id = 11, Nombre = "Azul Marino", CodigoCorto = "1AZ", Orden = 11, Activo = true },
                new CatalogoColor { Id = 12, Nombre = "Café",        CodigoCorto = "CA", Orden = 12, Activo = true }
            );

            // ─── Seed: Roles ───
            modelBuilder.Entity<Rol>().HasData(
                new Rol { Id = 1, Nombre = "Administrador", Descripcion = "Acceso completo a todas las secciones", Activo = true },
                new Rol { Id = 2, Nombre = "Vendedor",      Descripcion = "Pedidos, Clientes y Caja",              Activo = true },
                new Rol { Id = 3, Nombre = "Almacenero",    Descripcion = "Gestión de inventario",                 Activo = true },
                new Rol { Id = 4, Nombre = "Gerente",       Descripcion = "Acceso general sin Configuración",      Activo = true }
            );

            // ─── Seed: Permisos ───
            var todasSecciones   = new[] { "home", "pedidos", "ventas", "cotizaciones", "inventario", "clientes", "metricas", "caja", "configuracion", "compras" };
            var seccionesVendedor   = new[] { "pedidos", "ventas", "cotizaciones", "clientes", "caja" };
            var seccionesAlmacenero = new[] { "inventario", "compras" };
            var seccionesGerente    = new[] { "pedidos", "ventas", "cotizaciones", "inventario", "clientes", "metricas", "caja", "compras" };

            int permId = 1;
            foreach (var s in todasSecciones)
                modelBuilder.Entity<PermisoRol>().HasData(new PermisoRol { Id = permId++, RolId = 1, Seccion = s, PuedeVer = true, PuedeCrear = true, PuedeEditar = true, PuedeEliminar = true });

            foreach (var s in seccionesVendedor)
                modelBuilder.Entity<PermisoRol>().HasData(new PermisoRol { Id = permId++, RolId = 2, Seccion = s, PuedeVer = true, PuedeCrear = true, PuedeEditar = true, PuedeEliminar = false });

            foreach (var s in seccionesAlmacenero)
                modelBuilder.Entity<PermisoRol>().HasData(new PermisoRol { Id = permId++, RolId = 3, Seccion = s, PuedeVer = true, PuedeCrear = true, PuedeEditar = true, PuedeEliminar = false });

            foreach (var s in seccionesGerente)
                modelBuilder.Entity<PermisoRol>().HasData(new PermisoRol { Id = permId++, RolId = 4, Seccion = s, PuedeVer = true, PuedeCrear = true, PuedeEditar = true, PuedeEliminar = false });
        }
    }
}
