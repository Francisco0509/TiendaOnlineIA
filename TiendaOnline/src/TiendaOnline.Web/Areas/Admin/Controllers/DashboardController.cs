using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalProductos = await _context.Productos.CountAsync();
        ViewBag.ProductosSinStock = await _context.Productos.CountAsync(p => p.StockActual <= 0);
        ViewBag.OrdenesAbiertas = await _context.Ordenes.CountAsync(o =>
            o.Estado != EstadoOrden.EntregadaCerrada &&
            o.Estado != EstadoOrden.Cancelada);
        ViewBag.VentasTotales = await _context.Ordenes
            .Where(o => o.Estado != EstadoOrden.Cancelada)
            .SumAsync(o => (decimal?)o.Total) ?? 0m;

        return View();
    }
}