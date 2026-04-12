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

        public DbSet<CategoriaProducto> CategoriasProductos { get; set; }
        public DbSet<Ciudad> Ciudades { get; set; }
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

            // MovimientoInventario relaciones
            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Existencia)
                .WithMany(e => e.MovimientosInventario)
                .HasForeignKey(m => m.ExistenciaId)
                .OnDelete(DeleteBehavior.Cascade);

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

            // Direccion → Ciudad
            modelBuilder.Entity<Direccion>()
                .HasOne(d => d.Ciudad)
                .WithMany()
                .HasForeignKey(d => d.CiudadId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
