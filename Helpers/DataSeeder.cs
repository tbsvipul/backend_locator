using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;

namespace NaviDeals.AdminAPI.Helpers;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync()) return;

        var users = new[] {
            new User { UserId = Guid.NewGuid(), FirstName = "John", LastName = "Doe", Email = "john@example.com", Role = "customer", IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { UserId = Guid.NewGuid(), FirstName = "Jane", LastName = "Smith", Email = "jane@example.com", Role = "customer", IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { UserId = Guid.NewGuid(), FirstName = "Bob", LastName = "Wilson", Email = "bob@example.com", Role = "keeper", IsActive = true, CreatedAt = DateTime.UtcNow },
            new User { UserId = Guid.NewGuid(), FirstName = "Alice", LastName = "Brown", Email = "alice@example.com", Role = "customer", IsActive = false, CreatedAt = DateTime.UtcNow },
            new User { UserId = Guid.NewGuid(), FirstName = "Charlie", LastName = "Davis", Email = "charlie@example.com", Role = "admin", IsActive = true, CreatedAt = DateTime.UtcNow }
        };
        await db.Users.AddRangeAsync(users);
        await db.SaveChangesAsync();
    }
}
