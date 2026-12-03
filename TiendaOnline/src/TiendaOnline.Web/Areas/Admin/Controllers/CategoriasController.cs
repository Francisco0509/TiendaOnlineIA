using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CategoriasController : Controller
{
    private readonly AppDbContext _context;

    public CategoriasController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var categorias = await _context.Categorias
            .Include(c => c.Productos)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        return View(categorias);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(string nombre, string? descripcion)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            TempData["Error"] = "El nombre de la categoría es obligatorio.";
            return RedirectToAction(nameof(Index));
        }

        var nombreLimpio = nombre.Trim();
        var duplicada = await _context.Categorias
            .AnyAsync(c => c.Nombre.ToLower() == nombreLimpio.ToLower());

        if (duplicada)
        {
            TempData["Error"] = "Ya existe una categoría con ese nombre.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categorias.Add(new Categoria
        {
            Nombre = nombreLimpio,
            Activa = true
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Categoría creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, string nombre, string? descripcion, bool activa)
    {
        var categoria = await _context.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            TempData["Error"] = "El nombre de la categoría es obligatorio.";
            return RedirectToAction(nameof(Index));
        }

        var nombreLimpio = nombre.Trim();
        var duplicada = await _context.Categorias
            .AnyAsync(c => c.Id != id && c.Nombre.ToLower() == nombreLimpio.ToLower());

        if (duplicada)
        {
            TempData["Error"] = "Otra categoría ya usa ese nombre.";
            return RedirectToAction(nameof(Index));
        }

        categoria.Nombre = nombreLimpio;
        categoria.Activa = activa;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Categoría actualizada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var categoria = await _context.Categorias
            .Include(c => c.Productos)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (categoria is null)
            return NotFound();

        if (categoria.Productos.Any())
        {
            categoria.Activa = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = "La categoría tiene productos asociados, por lo que se desactivó en lugar de eliminarse.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categorias.Remove(categoria);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Categoría eliminada.";
        return RedirectToAction(nameof(Index));
    }
}