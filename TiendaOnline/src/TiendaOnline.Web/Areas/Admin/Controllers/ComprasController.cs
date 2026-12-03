using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ComprasController : Controller
{
    private readonly AppDbContext _context;

    public ComprasController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var ordenesCompra = await _context.OrdenesCompra
            .Include(oc => oc.Proveedor)
            .Include(oc => oc.Detalles).ThenInclude(d => d.Producto)
            .OrderByDescending(oc => oc.FechaCreacion)
            .ToListAsync();

        ViewBag.Proveedores = new SelectList(
            await _context.Proveedores.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync(),
            "Id",
            "Nombre");

        ViewBag.Productos = new SelectList(
            await _context.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync(),
            "Id",
            "Nombre");

        ViewBag.ListaProveedores = await _context.Proveedores.OrderBy(p => p.Nombre).ToListAsync();

        return View(ordenesCompra);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearProveedor(string nombre, string? contacto, string? telefono, string? correo)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            TempData["Error"] = "El nombre del proveedor es obligatorio.";
            return RedirectToAction(nameof(Index));
        }

        _context.Proveedores.Add(new Proveedor
        {
            Nombre = nombre.Trim(),
            Contacto = contacto?.Trim(),
            Telefono = telefono?.Trim(),
            Correo = correo?.Trim(),
            Activo = true
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Proveedor registrado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearOrdenCompra(int proveedorId, int productoId, int cantidad, decimal costoUnitario)
    {
        if (cantidad <= 0 || costoUnitario < 0)
        {
            TempData["Error"] = "La cantidad debe ser mayor a cero y el costo no puede ser negativo.";
            return RedirectToAction(nameof(Index));
        }

        var total = cantidad * costoUnitario;

        var oc = new OrdenCompra
        {
            ProveedorId = proveedorId,
            FechaCreacion = DateTime.UtcNow,
            Recibida = false,
            Total = total,
            Detalles =
            [
                new DetalleOrdenCompra
                {
                    ProductoId = productoId,
                    Cantidad = cantidad,
                    CostoUnitario = costoUnitario
                }
            ]
        };

        _context.OrdenesCompra.Add(oc);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Orden de compra #{oc.Id} generada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecibirOrdenCompra(int id)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var oc = await _context.OrdenesCompra
            .Include(o => o.Detalles).ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (oc is null)
            return NotFound();

        if (oc.Recibida)
        {
            TempData["Error"] = $"La orden de compra #{oc.Id} ya fue recibida anteriormente.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var det in oc.Detalles)
        {
            var producto = det.Producto;
            var stockAnterior = producto.StockActual;
            var stockNuevo = stockAnterior + det.Cantidad;
            producto.StockActual = stockNuevo;

            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = producto.Id,
                Fecha = DateTime.UtcNow,
                Tipo = TipoMovimientoInventario.CompraProveedor,
                Cantidad = det.Cantidad,
                StockAnterior = stockAnterior,
                StockNuevo = stockNuevo,
                Referencia = $"OC-{oc.Id}"
            });
        }

        oc.Recibida = true;
        oc.FechaRecepcion = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"Orden de compra #{oc.Id} recibida. Stock y movimientos actualizados.";
        return RedirectToAction(nameof(Index));
    }
}