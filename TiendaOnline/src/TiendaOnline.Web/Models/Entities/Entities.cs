using TiendaOnline.Web.Models.Identity;

namespace TiendaOnline.Web.Models.Entities;

public enum TipoMovimientoInventario
{
    CompraProveedor = 1,
    VentaConfirmada = 2,
    CancelacionOrden = 3,
    AjusteManual = 4
}

public enum MetodoPago
{
    Tarjeta = 1,
    Efectivo = 2
}

public enum EstadoOrden
{
    PendientePago = 1,
    PagadaEnPreparacion = 2,
    EnCamino = 3,
    EntregadaCerrada = 4,
    Cancelada = 5
}

public enum UbicacionBanner
{
    Header = 1,
    Footer = 2
}

public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
}

public class Producto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    public decimal Precio { get; set; }
    public int StockActual { get; set; }
    public bool Activo { get; set; } = true;

    public byte[]? RowVersion { get; set; } // Concurrencia optimista en SQL Server

    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;

    public ICollection<MovimientoInventario> Movimientos { get; set; } = new List<MovimientoInventario>();
    public ICollection<DetalleOrden> DetallesOrden { get; set; } = new List<DetalleOrden>();
}

public class Proveedor
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Contacto { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<OrdenCompra> OrdenesCompra { get; set; } = new List<OrdenCompra>();
}

public class OrdenCompra
{
    public int Id { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaRecepcion { get; set; }
    public bool Recibida { get; set; }
    public decimal Total { get; set; }

    public int ProveedorId { get; set; }
    public Proveedor Proveedor { get; set; } = null!;

    public ICollection<DetalleOrdenCompra> Detalles { get; set; } = new List<DetalleOrdenCompra>();
}

public class DetalleOrdenCompra
{
    public int Id { get; set; }
    public int OrdenCompraId { get; set; }
    public OrdenCompra OrdenCompra { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}

public class MovimientoInventario
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public TipoMovimientoInventario Tipo { get; set; }
    public int Cantidad { get; set; } // Positivo = entrada, Negativo = salida
    public int StockAnterior { get; set; }
    public int StockNuevo { get; set; }
    public string? Referencia { get; set; } // Ej. "ORD-15", "OC-4", "AJUSTE-ADMIN"

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
}

public class Orden
{
    public int Id { get; set; }
    public string NumeroOrden { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaCierre { get; set; }
    public EstadoOrden Estado { get; set; } = EstadoOrden.PendientePago;
    public decimal Total { get; set; }
    public string? DireccionEntrega { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser Usuario { get; set; } = null!;

    public ICollection<DetalleOrden> Detalles { get; set; } = new List<DetalleOrden>();
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
}

public class DetalleOrden
{
    public int Id { get; set; }
    public int OrdenId { get; set; }
    public Orden Orden { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int Cantidad { get; set; }
    public decimal PrecioUnitarioCongelado { get; set; }
    public decimal Subtotal { get; set; }
}

public class Pago
{
    public int Id { get; set; }
    public MetodoPago Metodo { get; set; }
    public decimal Monto { get; set; }
    public bool Confirmado { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    public string? ReferenciaExterna { get; set; } // ID de transacción tarjeta o folio efectivo

    public int OrdenId { get; set; }
    public Orden Orden { get; set; } = null!;
}

public class BannerCarrusel
{
    public int Id { get; set; }
    public UbicacionBanner Ubicacion { get; set; } // Header o Footer
    public string? Titulo { get; set; }
    public string ImagenUrl { get; set; } = string.Empty;
    public string? UrlDestino { get; set; }
    public int OrdenVisualizacion { get; set; }
    public bool Activo { get; set; } = true;
}