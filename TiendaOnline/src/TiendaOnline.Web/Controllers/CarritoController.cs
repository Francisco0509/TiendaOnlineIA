using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Identity;
using TiendaOnline.Web.Models.ViewModels;
using TiendaOnline.Web.Services;

namespace TiendaOnline.Web.Controllers;

public class CarritoController : Controller
{
    private const string SessionKey = "CARRITO_ITEMS";
    private readonly AppDbContext _context;
    private readonly IOrdenService _ordenService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CarritoController(
        AppDbContext context,
        IOrdenService ordenService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _ordenService = ordenService;
        _userManager = userManager;
    }

    public IActionResult Index()
    {
        var items = ObtenerCarrito();
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Agregar(int productoId, int cantidad = 1)
    {
        if (cantidad <= 0) cantidad = 1;

        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == productoId && p.Activo);

        if (producto is null)
            return NotFound();

        if (producto.StockActual < cantidad)
        {
            TempData["Error"] = $"Solo hay {producto.StockActual} unidades disponibles de {producto.Nombre}.";
            return RedirectToAction("Index", "Home");
        }

        var carrito = ObtenerCarrito();
        var existente = carrito.FirstOrDefault(x => x.ProductoId == productoId);

        if (existente is not null)
        {
            var nuevaCantidad = existente.Cantidad + cantidad;
            if (nuevaCantidad > producto.StockActual)
            {
                TempData["Error"] = $"No puedes agregar más de {producto.StockActual} unidades de {producto.Nombre}.";
                return RedirectToAction(nameof(Index));
            }
            existente.Cantidad = nuevaCantidad;
            existente.StockDisponible = producto.StockActual;
            existente.PrecioUnitario = producto.Precio;
        }
        else
        {
            carrito.Add(new CarritoItemVm
            {
                ProductoId = producto.Id,
                Sku = producto.Sku,
                Nombre = producto.Nombre,
                ImagenUrl = producto.ImagenUrl,
                PrecioUnitario = producto.Precio,
                Cantidad = cantidad,
                StockDisponible = producto.StockActual
            });
        }

        GuardarCarrito(carrito);
        TempData["Success"] = $"{producto.Nombre} agregado al carrito.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Quitar(int productoId)
    {
        var carrito = ObtenerCarrito();
        carrito.RemoveAll(x => x.ProductoId == productoId);
        GuardarCarrito(carrito);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize]
    public IActionResult Checkout()
    {
        var items = ObtenerCarrito();
        if (items.Count == 0)
        {
            TempData["Error"] = "Tu carrito está vacío.";
            return RedirectToAction(nameof(Index));
        }

        return View(new CheckoutVm { Items = items });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutVm model)
    {
        var items = ObtenerCarrito();
        model.Items = items;

        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var resultado = await _ordenService.CrearOrdenAsync(
            user.Id,
            user.Email ?? string.Empty,
            string.IsNullOrWhiteSpace(user.NombreCompleto) ? (user.UserName ?? "Cliente") : user.NombreCompleto,
            model);

        if (!resultado.Exito || resultado.Orden is null)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return View(model);
        }

        HttpContext.Session.Remove(SessionKey);
        TempData["Success"] = $"¡Orden {resultado.Orden.NumeroOrden} creada con éxito!";
        return RedirectToAction("Confirmacion", new { numeroOrden = resultado.Orden.NumeroOrden });
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Confirmacion(string numeroOrden)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var orden = await _context.Ordenes
            .Include(o => o.Detalles).ThenInclude(d => d.Producto)
            .Include(o => o.Pagos)
            .FirstOrDefaultAsync(o => o.NumeroOrden == numeroOrden && o.UsuarioId == user.Id);

        if (orden is null) return NotFound();

        return View(orden);
    }

    private List<CarritoItemVm> ObtenerCarrito()
    {
        var json = HttpContext.Session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(json))
            return new List<CarritoItemVm>();

        return JsonSerializer.Deserialize<List<CarritoItemVm>>(json) ?? new List<CarritoItemVm>();
    }

    private void GuardarCarrito(List<CarritoItemVm> items)
    {
        HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(items));
    }
}