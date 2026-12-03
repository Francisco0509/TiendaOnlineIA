using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Identity;

namespace TiendaOnline.Web.Controllers;

[Authorize]
public class OrdenesController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrdenesController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> MisPedidos()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var ordenes = await _context.Ordenes
            .Include(o => o.Detalles)
            .Include(o => o.Pagos)
            .Where(o => o.UsuarioId == user.Id)
            .OrderByDescending(o => o.FechaCreacion)
            .ToListAsync();

        return View(ordenes);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var orden = await _context.Ordenes
            .Include(o => o.Detalles).ThenInclude(d => d.Producto)
            .Include(o => o.Pagos)
            .FirstOrDefaultAsync(o => o.Id == id && o.UsuarioId == user.Id);

        if (orden is null)
            return NotFound();

        return View(orden);
    }
}