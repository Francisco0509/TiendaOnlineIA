using System.ComponentModel.DataAnnotations;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Models.ViewModels;

public class CarritoItemVm
{
    public int ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? ImagenUrl { get; set; }
    public decimal PrecioUnitario { get; set; }
    public int Cantidad { get; set; }
    public int StockDisponible { get; set; }
    public decimal Subtotal => PrecioUnitario * Cantidad;
}

public class CheckoutVm
{
    public List<CarritoItemVm> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.Subtotal);

    [Required(ErrorMessage = "La dirección de entrega es obligatoria.")]
    [MaxLength(300)]
    public string DireccionEntrega { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona un método de pago.")]
    public MetodoPago MetodoPago { get; set; } = MetodoPago.Tarjeta;

    // Datos simulados/referencia para tarjeta (en producción se reemplaza por token/SDK de pasarela)
    [MaxLength(20)]
    public string? TerminacionTarjeta { get; set; }

    [MaxLength(120)]
    public string? ReferenciaPago { get; set; }
}