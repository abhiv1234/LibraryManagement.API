using LibraryManagement.API.Common;
using LibraryManagement.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Data;

/// <summary>Creates a default admin account and a few starter categories on first run.</summary>
public static class DbSeeder
{
    private static readonly string[] DefaultCategories =
        ["Fiction", "Non-Fiction", "Science", "Technology", "History", "Biography", "Children"];

    public static async Task SeedAsync(LibraryDbContext db, IConfiguration config, ILogger logger)
    {
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(DefaultCategories.Select(name => new Category { Name = name }));
            await db.SaveChangesAsync();
        }

        if (await db.Members.AnyAsync(m => m.Role == Constants.Roles.Admin))
            return;

        var email = (config["Seed:AdminEmail"] ?? "admin@library.local").Trim().ToLowerInvariant();
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No admin account exists and Seed:AdminPassword is not set - skipping admin seeding.");
            return;
        }

        var now = DateTime.UtcNow;
        db.Members.Add(new Member
        {
            FullName = "Library Administrator",
            Email = email,
            PasswordHash = PasswordHasher.Hash(password),
            Role = Constants.Roles.Admin,
            MembershipStartUtc = now,
            MembershipExpiresUtc = now.AddYears(10)
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded admin account {Email}.", email);
    }
}
