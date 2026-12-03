using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TiendaOnline.Web.Data;
using TiendaOnline.Web.Models.Entities;
using TiendaOnline.Web.Models.Identity;

namespace TiendaOnline.Web.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = serviceProvider.GetRequiredService<AppDbContext>();

        // 1. Roles iniciales
        string[] roles = ["Admin", "Cliente"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Usuario Administrador inicial
        const string adminEmail = "admin@tienda.local";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                NombreCompleto = "Administrador General",
                EmailConfirmed = true,
                TemaPreferido = "light"
            };

            var result = await userManager.CreateAsync(adminUser, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // 3. Categorías iniciales
        if (!await dbContext.Categorias.AnyAsync())
        {
            string[] categoriasIniciales =
            [
                "Electrónica",
                "Hogar",
                "Accesorios",
                "Deportes"
            ];

            foreach (var nombreCategoria in categoriasIniciales)
            {
                dbContext.Categorias.Add(new Categoria
                {
                    Nombre = nombreCategoria,
                    Activa = true
                });
            }

            await dbContext.SaveChangesAsync();
        }
    }
}