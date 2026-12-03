using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;
using TiendaOnline.Web.Models.ViewModels;

namespace TiendaOnline.Web.Services;

public interface IOrdenService
{
    Task<(bool Exito, string Mensaje, Orden? Orden)> CrearOrdenAsync(
        string usuarioId,
        string correoCliente,
        string nombreCliente,
        CheckoutVm checkout);
}

public class OrdenService : IOrdenService
{
    private readonly AppDbContext _context;
    private readonly ICorreoService _correoService;
    private readonly ILogger<OrdenService> _logger;

    public OrdenService(
        AppDbContext context,
        ICorreoService correoService,
        ILogger<OrdenService> logger)
    {
        _context = context;
        _correoService = correoService;
        _logger = logger;
    }

    public async Task<(bool Exito, string Mensaje, Orden? Orden)> CrearOrdenAsync(
        string usuarioId,
        string correoCliente,
        string nombreCliente,
        CheckoutVm checkout)
    {
        if (checkout.Items.Count == 0)
            return (false, "El carrito está vacío.", null);

        await using var tx = await _context.Database.BeginTransactionAsync();

        try
        {
            var idsProductos = checkout.Items.Select(i => i.ProductoId).Distinct().ToList();
            var productosDb = await _context.Productos
                .Where(p => idsProductos.Contains(p.Id))
                .ToListAsync();

            var orden = new Orden
            {
                NumeroOrden = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
                FechaCreacion = DateTime.UtcNow,
                UsuarioId = usuarioId,
                DireccionEntrega = checkout.DireccionEntrega.Trim(),
                Estado = checkout.MetodoPago == MetodoPago.Tarjeta
                    ? EstadoOrden.PagadaEnPreparacion
                    : EstadoOrden.PendientePago
            };

            decimal totalOrden = 0m;

            foreach (var item in checkout.Items)
            {
                var producto = productosDb.FirstOrDefault(p => p.Id == item.ProductoId);
                if (producto is null || !producto.Activo)
                {
                    await tx.RollbackAsync();
                    return (false, $"El producto '{item.Nombre}' ya no está disponible.", null);
                }

                if (item.Cantidad <= 0 || producto.StockActual < item.Cantidad)
                {
                    await tx.RollbackAsync();
                    return (false, $"Stock insuficiente para '{producto.Nombre}' (disponible: {producto.StockActual}).", null);
                }

                var stockAnterior = producto.StockActual;
                var stockNuevo = stockAnterior - item.Cantidad;
                producto.StockActual = stockNuevo;

                var subtotal = producto.Precio * item.Cantidad;
                totalOrden += subtotal;

                orden.Detalles.Add(new DetalleOrden
                {
                    ProductoId = producto.Id,
                    Cantidad = item.Cantidad,
                    PrecioUnitarioCongelado = producto.Precio,
                    Subtotal = subtotal
                });

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ProductoId = producto.Id,
                    Fecha = DateTime.UtcNow,
                    Tipo = TipoMovimientoInventario.VentaConfirmada,
                    Cantidad = -item.Cantidad,
                    StockAnterior = stockAnterior,
                    StockNuevo = stockNuevo,
                    Referencia = orden.NumeroOrden
                });
            }

            orden.Total = totalOrden;

            var referenciaPago = checkout.MetodoPago == MetodoPago.Tarjeta
                ? (string.IsNullOrWhiteSpace(checkout.ReferenciaPago)
                    ? $"TXN-{Guid.NewGuid().ToString("N")[..10].ToUpper()}"
                    : checkout.ReferenciaPago.Trim())
                : "PAGO-EFECTIVO-ENTREGA";

            orden.Pagos.Add(new Pago
            {
                Metodo = checkout.MetodoPago,
                Monto = totalOrden,
                Confirmado = checkout.MetodoPago == MetodoPago.Tarjeta,
                FechaRegistro = DateTime.UtcNow,
                ReferenciaExterna = referenciaPago
            });

            _context.Ordenes.Add(orden);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            try
            {
                await _correoService.EnviarConfirmacionOrdenAsync(
                    correoCliente,
                    nombreCliente,
                    orden.NumeroOrden,
                    orden.Total,
                    checkout.MetodoPago.ToString());
            }
            catch (Exception exCorreo)
            {
                _logger.LogError(exCorreo, "Error al enviar correo de confirmación para {NumeroOrden}", orden.NumeroOrden);
            }

            return (true, "Orden creada correctamente.", orden);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            return (false, "Otro usuario modificó el stock al mismo tiempo. Intenta de nuevo.", null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Error al procesar el checkout");
            return (false, "Ocurrió un error al procesar tu orden.", null);
        }
    }
}