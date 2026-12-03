using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProductosController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;

    public ProductosController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var productos = await _context.Productos
            .Include(p => p.Categoria)
            .OrderByDescending(p => p.Id)
            .ToListAsync();

        await CargarCategoriasAsync();

        return View(productos);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        string sku,
        string nombre,
        string? descripcion,
        int categoriaId,
        decimal precio,
        int stockInicial,
        IFormFile? imagenArchivo)
    {
        if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(nombre) || precio < 0 || stockInicial < 0)
        {
            TempData["Error"] = "Verifica SKU, nombre, precio y stock inicial.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Productos.AnyAsync(p => p.Sku == sku.Trim()))
        {
            TempData["Error"] = "Ya existe un producto con ese SKU.";
            return RedirectToAction(nameof(Index));
        }

        string? imagenUrl = null;
        if (imagenArchivo is not null && imagenArchivo.Length > 0)
        {
            imagenUrl = await GuardarImagenProductoAsync(imagenArchivo);
            if (imagenUrl is null)
            {
                TempData["Error"] = "Formato de imagen no válido (usa JPG, PNG o WEBP).";
                return RedirectToAction(nameof(Index));
            }
        }

        await using var tx = await _context.Database.BeginTransactionAsync();

        var producto = new Producto
        {
            Sku = sku.Trim(),
            Nombre = nombre.Trim(),
            Descripcion = descripcion?.Trim(),
            CategoriaId = categoriaId,
            Precio = precio,
            StockActual = stockInicial,
            ImagenUrl = imagenUrl,
            Activo = true
        };

        _context.Productos.Add(producto);
        await _context.SaveChangesAsync();

        if (stockInicial > 0)
        {
            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = producto.Id,
                Tipo = TipoMovimientoInventario.AjusteManual,
                Cantidad = stockInicial,
                StockAnterior = 0,
                StockNuevo = stockInicial,
                Referencia = $"ALTA-PROD-{producto.Id}"
            });
            await _context.SaveChangesAsync();
        }

        await tx.CommitAsync();

        TempData["Success"] = "Producto creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        string sku,
        string nombre,
        string? descripcion,
        int categoriaId,
        decimal precio,
        bool activo,
        IFormFile? imagenArchivo)
    {
        var producto = await _context.Productos.FindAsync(id);
        if (producto is null)
            return NotFound();

        if (await _context.Productos.AnyAsync(p => p.Sku == sku.Trim() && p.Id != id))
        {
            TempData["Error"] = "Ese SKU ya lo usa otro producto.";
            return RedirectToAction(nameof(Index));
        }

        producto.Sku = sku.Trim();
        producto.Nombre = nombre.Trim();
        producto.Descripcion = descripcion?.Trim();
        producto.CategoriaId = categoriaId;
        producto.Precio = precio;
        producto.Activo = activo;

        if (imagenArchivo is not null && imagenArchivo.Length > 0)
        {
            var nuevaUrl = await GuardarImagenProductoAsync(imagenArchivo);
            if (nuevaUrl is not null)
            {
                producto.ImagenUrl = nuevaUrl;
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Producto actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarStock(int productoId, int cantidad, string? motivo)
    {
        if (cantidad == 0)
        {
            TempData["Error"] = "La cantidad a ajustar no puede ser cero.";
            return RedirectToAction(nameof(Index));
        }

        await using var tx = await _context.Database.BeginTransactionAsync();

        var producto = await _context.Productos.FindAsync(productoId);
        if (producto is null)
            return NotFound();

        var stockAnterior = producto.StockActual;
        var stockNuevo = stockAnterior + cantidad;

        if (stockNuevo < 0)
        {
            TempData["Error"] = "El ajuste dejaría el stock en negativo.";
            return RedirectToAction(nameof(Index));
        }

        producto.StockActual = stockNuevo;

        _context.MovimientosInventario.Add(new MovimientoInventario
        {
            ProductoId = producto.Id,
            Tipo = TipoMovimientoInventario.AjusteManual,
            Cantidad = cantidad,
            StockAnterior = stockAnterior,
            StockNuevo = stockNuevo,
            Referencia = string.IsNullOrWhiteSpace(motivo) ? $"AJUSTE-{DateTime.UtcNow:yyyyMMddHHmm}" : motivo.Trim()
        });

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"Stock actualizado ({stockAnterior} -> {stockNuevo}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var producto = await _context.Productos
            .Include(p => p.DetallesOrden)
            .Include(p => p.Movimientos)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto is null)
            return NotFound();

        if (producto.DetallesOrden.Any() || producto.Movimientos.Any())
        {
            producto.Activo = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = "El producto tenía historial, por lo que se desactivó en lugar de borrarse.";
            return RedirectToAction(nameof(Index));
        }

        _context.Productos.Remove(producto);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Producto eliminado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> GuardarImagenProductoAsync(IFormFile archivo)
    {
        var permitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!permitidas.Contains(ext))
            return null;

        var carpeta = Path.Combine(_env.WebRootPath, "uploads", "productos");
        Directory.CreateDirectory(carpeta);

        var nombre = $"{Guid.NewGuid()}{ext}";
        var ruta = Path.Combine(carpeta, nombre);

        await using var stream = new FileStream(ruta, FileMode.Create);
        await archivo.CopyToAsync(stream);

        return $"/uploads/productos/{nombre}";
    }

    private async Task CargarCategoriasAsync(int? categoriaSeleccionada = null)
    {
        var categorias = await _context.Categorias
            .Where(c => c.Activa)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        ViewBag.Categorias = new SelectList(categorias, "Id", "Nombre", categoriaSeleccionada);
        ViewBag.CategoriasLista = categorias;
    }

}