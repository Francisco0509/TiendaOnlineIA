using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrdenesController : Controller
{
    private readonly AppDbContext _context;

    public OrdenesController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(EstadoOrden? filtroEstado = null, bool soloAbiertas = true)
    {
        var query = _context.Ordenes
            .Include(o => o.Usuario)
            .Include(o => o.Detalles).ThenInclude(d => d.Producto)
            .Include(o => o.Pagos)
            .AsQueryable();

        if (filtroEstado.HasValue)
        {
            query = query.Where(o => o.Estado == filtroEstado.Value);
        }
        else if (soloAbiertas)
        {
            query = query.Where(o =>
                o.Estado != EstadoOrden.EntregadaCerrada &&
                o.Estado != EstadoOrden.Cancelada);
        }

        var ordenes = await query
            .OrderByDescending(o => o.FechaCreacion)
            .ToListAsync();

        ViewBag.FiltroEstado = filtroEstado;
        ViewBag.SoloAbiertas = soloAbiertas;

        return View(ordenes);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, EstadoOrden nuevoEstado)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var orden = await _context.Ordenes
            .Include(o => o.Detalles).ThenInclude(d => d.Producto)
            .Include(o => o.Pagos)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (orden is null)
            return NotFound();

        if (orden.Estado == EstadoOrden.EntregadaCerrada || orden.Estado == EstadoOrden.Cancelada)
        {
            TempData["Error"] = $"La orden {orden.NumeroOrden} ya está cerrada ({orden.Estado}) y no puede modificarse.";
            return RedirectToAction(nameof(Index));
        }

        // Si se cancela, reponemos stock y registramos movimiento
        if (nuevoEstado == EstadoOrden.Cancelada)
        {
            foreach (var detalle in orden.Detalles)
            {
                var producto = detalle.Producto;
                var stockAnterior = producto.StockActual;
                var stockNuevo = stockAnterior + detalle.Cantidad;
                producto.StockActual = stockNuevo;

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    ProductoId = producto.Id,
                    Fecha = DateTime.UtcNow,
                    Tipo = TipoMovimientoInventario.CancelacionOrden,
                    Cantidad = detalle.Cantidad,
                    StockAnterior = stockAnterior,
                    StockNuevo = stockNuevo,
                    Referencia = $"CANCEL-{orden.NumeroOrden}"
                });
            }

            orden.Estado = EstadoOrden.Cancelada;
            orden.FechaCierre = DateTime.UtcNow;
        }
        else
        {
            orden.Estado = nuevoEstado;

            if (nuevoEstado == EstadoOrden.EntregadaCerrada)
            {
                orden.FechaCierre = DateTime.UtcNow;

                // Si era pago en efectivo pendiente, lo marcamos como cobrado al entregar
                foreach (var pago in orden.Pagos.Where(p => !p.Confirmado))
                {
                    pago.Confirmado = true;
                }
            }
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Success"] = $"Orden {orden.NumeroOrden} actualizada a '{orden.Estado}'.";
        return RedirectToAction(nameof(Index));
    }
}