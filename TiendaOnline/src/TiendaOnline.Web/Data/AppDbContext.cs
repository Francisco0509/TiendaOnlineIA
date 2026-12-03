using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Models.Entities;
using TiendaOnline.Web.Models.Identity;

namespace TiendaOnline.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<OrdenCompra> OrdenesCompra => Set<OrdenCompra>();
    public DbSet<DetalleOrdenCompra> DetalleOrdenesCompra => Set<DetalleOrdenCompra>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<Orden> Ordenes => Set<Orden>();
    public DbSet<DetalleOrden> DetalleOrdenes => Set<DetalleOrden>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<BannerCarrusel> BannersCarrusel => Set<BannerCarrusel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Producto>(entity =>
        {
            entity.Property(p => p.Sku).HasMaxLength(50).IsRequired();
            entity.HasIndex(p => p.Sku).IsUnique();
            entity.Property(p => p.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(p => p.Precio).HasColumnType("decimal(18,2)");
            entity.Property(p => p.RowVersion).IsRowVersion();

            entity.HasOne(p => p.Categoria)
                  .WithMany(c => c.Productos)
                  .HasForeignKey(p => p.CategoriaId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Proveedor>(entity =>
        {
            entity.Property(p => p.Nombre).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<OrdenCompra>(entity =>
        {
            entity.Property(oc => oc.Total).HasColumnType("decimal(18,2)");
            entity.HasOne(oc => oc.Proveedor)
                  .WithMany(p => p.OrdenesCompra)
                  .HasForeignKey(oc => oc.ProveedorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DetalleOrdenCompra>(entity =>
        {
            entity.Property(d => d.CostoUnitario).HasColumnType("decimal(18,2)");
            entity.HasOne(d => d.OrdenCompra)
                  .WithMany(oc => oc.Detalles)
                  .HasForeignKey(d => d.OrdenCompraId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Producto)
                  .WithMany()
                  .HasForeignKey(d => d.ProductoId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MovimientoInventario>(entity =>
        {
            entity.Property(m => m.Referencia).HasMaxLength(80);
            entity.HasOne(m => m.Producto)
                  .WithMany(p => p.Movimientos)
                  .HasForeignKey(m => m.ProductoId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Orden>(entity =>
        {
            entity.Property(o => o.NumeroOrden).HasMaxLength(40).IsRequired();
            entity.HasIndex(o => o.NumeroOrden).IsUnique();
            entity.Property(o => o.Total).HasColumnType("decimal(18,2)");
            entity.Property(o => o.DireccionEntrega).HasMaxLength(300);

            entity.HasOne<ApplicationUser>(o => o.Usuario)
                  .WithMany(u => u.Ordenes)
                  .HasForeignKey(o => o.UsuarioId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DetalleOrden>(entity =>
        {
            entity.Property(d => d.PrecioUnitarioCongelado).HasColumnType("decimal(18,2)");
            entity.Property(d => d.Subtotal).HasColumnType("decimal(18,2)");

            entity.HasOne(d => d.Orden)
                  .WithMany(o => o.Detalles)
                  .HasForeignKey(d => d.OrdenId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Producto)
                  .WithMany(p => p.DetallesOrden)
                  .HasForeignKey(d => d.ProductoId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Pago>(entity =>
        {
            entity.Property(p => p.Monto).HasColumnType("decimal(18,2)");
            entity.Property(p => p.ReferenciaExterna).HasMaxLength(120);

            entity.HasOne(p => p.Orden)
                  .WithMany(o => o.Pagos)
                  .HasForeignKey(p => p.OrdenId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BannerCarrusel>(entity =>
        {
            entity.Property(b => b.Titulo).HasMaxLength(120);
            entity.Property(b => b.ImagenUrl).HasMaxLength(300).IsRequired();
            entity.Property(b => b.UrlDestino).HasMaxLength(300);
        });
    }
}