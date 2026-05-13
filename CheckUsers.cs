using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;

namespace Scratch
{
    public class CheckUsers
    {
        public static async Task Run(AppDbContext db)
        {
            var userCount = await db.Users.CountAsync();
            Console.WriteLine($"Total users in database: {userCount}");
            
            if (userCount > 0) {
                var topUsers = await db.Users.Take(5).ToListAsync();
                foreach (var u in topUsers) {
                    Console.WriteLine($"- {u.FirstName} {u.LastName} ({u.Email})");
                }
            } else {
                Console.WriteLine("No users found. Seeding 5 test users...");
                var users = new[] {
                    new User { UserId = Guid.NewGuid(), FirstName = "John", LastName = "Doe", Email = "john@example.com", Role = "customer", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new User { UserId = Guid.NewGuid(), FirstName = "Jane", LastName = "Smith", Email = "jane@example.com", Role = "customer", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new User { UserId = Guid.NewGuid(), FirstName = "Bob", LastName = "Wilson", Email = "bob@example.com", Role = "keeper", IsActive = true, CreatedAt = DateTime.UtcNow },
                    new User { UserId = Guid.NewGuid(), FirstName = "Alice", LastName = "Brown", Email = "alice@example.com", Role = "customer", IsActive = false, CreatedAt = DateTime.UtcNow },
                    new User { UserId = Guid.NewGuid(), FirstName = "Charlie", LastName = "Davis", Email = "charlie@example.com", Role = "admin", IsActive = true, CreatedAt = DateTime.UtcNow }
                };
                await db.Users.AddRangeAsync(users);
                await db.SaveChangesAsync();
                Console.WriteLine("Seed completed.");
            }
        }
    }
}
