using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.ViewComponents;

public class CarruselBannerViewComponent : ViewComponent
{
    private readonly AppDbContext _context;

    public CarruselBannerViewComponent(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync(UbicacionBanner ubicacion)
    {
        var banners = await _context.BannersCarrusel
            .Where(b => b.Ubicacion == ubicacion && b.Activo)
            .OrderBy(b => b.OrdenVisualizacion)
            .ToListAsync();

        ViewBag.Ubicacion = ubicacion;
        return View(banners);
    }
}