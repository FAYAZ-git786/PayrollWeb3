using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PayrollWeb.Models;

namespace PayrollWeb.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(PayrollDbContext db, IConfiguration cfg)
    {
        if (!await db.Users.AnyAsync())
        {
            var hasher = new PasswordHasher<AppUser>();
            var adminUser = (cfg["ADMIN_USERNAME"] ?? "admin").Trim().ToLowerInvariant();
            var adminPass = cfg["ADMIN_PASSWORD"];
            if (string.IsNullOrWhiteSpace(adminPass))
                adminPass = "admin123";

            var admin = new AppUser { Username = adminUser, Role = "Admin", EmployeeId = null };
            admin.PasswordHash = hasher.HashPassword(admin, adminPass);
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}
