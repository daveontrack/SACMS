using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SCMS.Domain.Entities;
using SCMS.Domain.Enums;
using SCMS.Infrastructure.Identity;

namespace SCMS.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var db = sp.GetRequiredService<AppDbContext>();

        string[] roles = { "SuperAdmin", "BusinessOwner", "Manager", "SalesManager", "Salesperson", "Accountant" };
        foreach (var r in roles)
        {
            if (!await roleManager.RoleExistsAsync(r))
                await roleManager.CreateAsync(new IdentityRole<Guid>(r));
        }

        // Admin from env
        var adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@scms.local";
        var adminPass = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ?? "Admin@12345";
        var adminName = Environment.GetEnvironmentVariable("ADMIN_FULLNAME") ?? "Super Administrator";

        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin == null)
        {
            var admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, FullName = adminName, EmailConfirmed = true, IsActive = true, MustChangePassword = true };
            var result = await userManager.CreateAsync(admin, adminPass);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "SuperAdmin");
            }
        }
        else
        {
            // Force password change if still using the default seeded password
            if (await userManager.CheckPasswordAsync(existingAdmin, adminPass) && !existingAdmin.MustChangePassword)
            {
                existingAdmin.MustChangePassword = true;
                await userManager.UpdateAsync(existingAdmin);
            }
        }

        // Default branch
        if (!await db.Branches.AnyAsync())
        {
            db.Branches.Add(new Branch { Name = "Main Branch", Code = "MAIN", Status = BranchStatus.Active });
            await db.SaveChangesAsync();
        }

        // Default settings
        var defaults = new List<(string key, string value, string group)>
        {
            ("currency", "ETB", "General"),
            ("currency_symbol", "ብር", "General"),
            ("tax_rate", "15", "Tax"),
            ("allow_negative_stock", "false", "Inventory"),
            ("invoice_prefix", "INV", "Sales"),
        };
        foreach (var (k, v, g) in defaults)
        {
            if (!await db.BusinessSettings.AnyAsync(s => s.Key == k))
                db.BusinessSettings.Add(new BusinessSetting { Key = k, Value = v, Group = g });
        }
        await db.SaveChangesAsync();
    }
}
