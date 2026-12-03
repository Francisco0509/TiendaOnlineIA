using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReportesController : Controller
{
    private readonly AppDbContext _context;

    public ReportesController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Ventas(DateTime? desde = null, DateTime? hasta = null)
    {
        var fechaInicio = (desde ?? DateTime.UtcNow.AddDays(-30)).Date;
        var fechaFin = (hasta ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1);

        var ordenes = await _context.Ordenes
            .Include(o => o.Usuario)
            .Include(o => o.Detalles)
            .Where(o => o.Estado != EstadoOrden.Cancelada
                        && o.FechaCreacion >= fechaInicio
                        && o.FechaCreacion <= fechaFin)
            .OrderByDescending(o => o.FechaCreacion)
            .ToListAsync();

        ViewBag.Desde = fechaInicio.ToString("yyyy-MM-dd");
        ViewBag.Hasta = (hasta ?? DateTime.UtcNow).ToString("yyyy-MM-dd");
        ViewBag.TotalVentas = ordenes.Sum(o => o.Total);
        ViewBag.TotalUnidades = ordenes.SelectMany(o => o.Detalles).Sum(d => d.Cantidad);

        return View(ordenes);
    }

    public async Task<IActionResult> Stock(bool soloBajoStock = false, int umbralBajoStock = 5)
    {
        var query = _context.Productos
            .Include(p => p.Categoria)
            .AsQueryable();

        if (soloBajoStock)
        {
            query = query.Where(p => p.StockActual <= umbralBajoStock);
        }

        var productos = await query
            .OrderBy(p => p.StockActual)
            .ThenBy(p => p.Nombre)
            .ToListAsync();

        ViewBag.SoloBajoStock = soloBajoStock;
        ViewBag.UmbralBajoStock = umbralBajoStock;
        ViewBag.ValorTotalInventario = productos.Sum(p => p.Precio * p.StockActual);

        return View(productos);
    }

    public async Task<IActionResult> Movimientos(
        TipoMovimientoInventario? tipo = null,
        DateTime? desde = null,
        DateTime? hasta = null)
    {
        var fechaInicio = (desde ?? DateTime.UtcNow.AddDays(-30)).Date;
        var fechaFin = (hasta ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1);

        var query = _context.MovimientosInventario
            .Include(m => m.Producto)
            .Where(m => m.Fecha >= fechaInicio && m.Fecha <= fechaFin);

        if (tipo.HasValue)
        {
            query = query.Where(m => m.Tipo == tipo.Value);
        }

        var movimientos = await query
            .OrderByDescending(m => m.Fecha)
            .ToListAsync();

        ViewBag.TipoSeleccionado = tipo;
        ViewBag.Desde = fechaInicio.ToString("yyyy-MM-dd");
        ViewBag.Hasta = (hasta ?? DateTime.UtcNow).ToString("yyyy-MM-dd");

        return View(movimientos);
    }
}