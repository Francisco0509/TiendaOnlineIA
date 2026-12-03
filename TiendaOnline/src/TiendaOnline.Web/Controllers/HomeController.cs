using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;

namespace TiendaOnline.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? categoriaId = null, string? busqueda = null)
    {
        var query = _context.Productos
            .Include(p => p.Categoria)
            .Where(p => p.Activo)
            .AsQueryable();

        if (categoriaId.HasValue)
        {
            query = query.Where(p => p.CategoriaId == categoriaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim();
            query = query.Where(p =>
                p.Nombre.Contains(termino) ||
                p.Sku.Contains(termino) ||
                (p.Descripcion != null && p.Descripcion.Contains(termino)));
        }

        var productos = await query
            .OrderByDescending(p => p.StockActual > 0) // Primero los disponibles
            .ThenBy(p => p.Nombre)
            .ToListAsync();

        ViewBag.Categorias = new SelectList(
            await _context.Categorias.Where(c => c.Activa).OrderBy(c => c.Nombre).ToListAsync(),
            "Id",
            "Nombre",
            categoriaId);

        ViewBag.Busqueda = busqueda;
        ViewBag.CategoriaSeleccionada = categoriaId;

        return View(productos);
    }

    public IActionResult Error()
    {
        return View();
    }
}