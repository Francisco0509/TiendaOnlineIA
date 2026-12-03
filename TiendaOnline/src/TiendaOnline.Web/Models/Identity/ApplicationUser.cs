using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
using TiendaOnline.Web.Models.Entities;

namespace TiendaOnline.Web.Models.Identity;

public class ApplicationUser : IdentityUser
{
    [MaxLength(120)]
    public string NombreCompleto { get; set; } = string.Empty;

    [MaxLength(20)]
    public string TemaPreferido { get; set; } = "light"; // "light" o "dark"

    public ICollection<Orden> Ordenes { get; set; } = new List<Orden>();
}