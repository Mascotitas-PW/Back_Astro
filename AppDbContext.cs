using Microsoft.EntityFrameworkCore;
using back.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Usuarios => Set<User>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<DetallePedido> DetallePedidos => Set<DetallePedido>();
    public DbSet<Domicilio> Domicilios => Set<Domicilio>();
    public DbSet<CotizacionEnvio> CotizacionesEnvio => Set<CotizacionEnvio>();
    public DbSet<AceptacionLegal> AceptacionesLegales => Set<AceptacionLegal>();

    public DbSet<Factura> Facturas => Set<Factura>();
    public DbSet<DatosFiscalesCliente> DatosFiscalesClientes => Set<DatosFiscalesCliente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().Property(usuario => usuario.EmailVerificado).HasDefaultValue(true);
        modelBuilder.Entity<User>().Property(usuario => usuario.IntentosCodigoVerificacion).HasDefaultValue(0);

        modelBuilder.Entity<Pedido>(e =>
        {
            e.ToTable("Pedido");
            e.Property(p => p.Id).HasColumnName("Id");
            e.Property(p => p.Fecha).HasColumnName("Fecha");
            e.Property(p => p.Total).HasColumnName("Total");
            e.Property(p => p.Status).HasColumnName("Status");
            e.Property(p => p.UsuarioId).HasColumnName("UsuarioId");
            e.Property(p => p.NombreCompleto).HasColumnName("NombreCompleto");
            e.Property(p => p.DireccionEntrega).HasColumnName("DireccionEntrega");
            e.Property(p => p.Telefono).HasColumnName("Telefono");
        });

        modelBuilder.Entity<DetallePedido>(e =>
        {
            e.ToTable("DetallePedido");
            e.Property(d => d.Id).HasColumnName("Id");
            e.Property(d => d.PedidoId).HasColumnName("PedidoId");
            e.Property(d => d.ProductoId).HasColumnName("ProductoId");
            e.Property(d => d.Cantidad).HasColumnName("Cantidad");
            e.Property(d => d.PrecioUnitario).HasColumnName("PrecioUnitario");
        });

        modelBuilder.Entity<Domicilio>().ToTable("Domicilio");
        modelBuilder.Entity<CotizacionEnvio>().ToTable("CotizacionEnvio");
        modelBuilder.Entity<AceptacionLegal>().ToTable("AceptacionLegal");
        modelBuilder.Entity<Factura>(e =>
        {
            e.ToTable("Factura");
            e.Property(f => f.FechaEmision).HasColumnType("timestamp without time zone");
        });
        modelBuilder.Entity<DatosFiscalesCliente>().ToTable("DatosFiscalesCliente");

        modelBuilder.Entity<Categoria>().HasData(
            new Categoria { Id = 1, Nombre = "Alimentos" },
            new Categoria { Id = 2, Nombre = "Juguetes" },
            new Categoria { Id = 3, Nombre = "Accesorios" }
        );

        modelBuilder.Entity<Producto>().HasData(
            new Producto { Id = 1, Nombre = "Croquetas CroqDog 5kg", Precio = 350.00m, Imagen = "croquetas.png", Stock = 20, CategoriaId = 1 },
            new Producto { Id = 2, Nombre = "Sobre Gourmet Gato", Precio = 25.50m, Imagen = "sobre.png", Stock = 50, CategoriaId = 1 },
            new Producto { Id = 3, Nombre = "Pelota de Goma Chillona", Precio = 80.00m, Imagen = "pelota.png", Stock = 15, CategoriaId = 2 },
            new Producto { Id = 4, Nombre = "Ratón con Plumas", Precio = 45.00m, Imagen = "raton.png", Stock = 30, CategoriaId = 2 },
            new Producto { Id = 5, Nombre = "Collar Antipulgas", Precio = 120.00m, Imagen = "collar.png", Stock = 10, CategoriaId = 3 },
            new Producto { Id = 6, Nombre = "Cama Acolchonada Grande", Precio = 450.00m, Imagen = "cama.png", Stock = 5, CategoriaId = 3 }
        );
    }
}
