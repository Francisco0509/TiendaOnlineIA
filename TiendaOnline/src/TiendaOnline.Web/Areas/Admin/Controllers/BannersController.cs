using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class BannersController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public BannersController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var banners = await _context.BannersCarrusel
            .OrderBy(b => b.Ubicacion)
            .ThenBy(b => b.OrdenVisualizacion)
            .ToListAsync();

        return View(banners);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        UbicacionBanner ubicacion,
        string? titulo,
        string? urlDestino,
        int ordenVisualizacion,
        IFormFile? archivoImagen)
    {
        if (archivoImagen is null || archivoImagen.Length == 0)
        {
            TempData["Error"] = "Debes seleccionar una imagen.";
            return RedirectToAction(nameof(Index));
        }

        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(archivoImagen.FileName).ToLowerInvariant();
        if (!extensionesPermitidas.Contains(extension))
        {
            TempData["Error"] = "Solo se permiten imágenes JPG, PNG o WEBP.";
            return RedirectToAction(nameof(Index));
        }

        var carpetaDestino = Path.Combine(_env.WebRootPath, "uploads", "banners");
        Directory.CreateDirectory(carpetaDestino);

        var nombreArchivo = $"{Guid.NewGuid()}{extension}";
        var rutaCompleta = Path.Combine(carpetaDestino, nombreArchivo);

        await using var stream = new FileStream(rutaCompleta, FileMode.Create);
        await archivoImagen.CopyToAsync(stream);

        var banner = new BannerCarrusel
        {
            Ubicacion = ubicacion,
            Titulo = titulo,
            ImagenUrl = $"/uploads/banners/{nombreArchivo}",
            UrlDestino = urlDestino,
            OrdenVisualizacion = ordenVisualizacion,
            Activo = true
        };

        _context.BannersCarrusel.Add(banner);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Banner agregado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlternarActivo(int id)
    {
        var banner = await _context.BannersCarrusel.FindAsync(id);
        if (banner is not null)
        {
            banner.Activo = !banner.Activo;
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var banner = await _context.BannersCarrusel.FindAsync(id);
        if (banner is not null)
        {
            var rutaFisica = Path.Combine(_env.WebRootPath, banner.ImagenUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(rutaFisica))
            {
                System.IO.File.Delete(rutaFisica);
            }

            _context.BannersCarrusel.Remove(banner);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}