using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;

namespace Scratch
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql("Host=localhost;Port=5432;Database=navideals_dev;Username=postgres;Password=admin;")
                .Options;

            using var db = new AppDbContext(options);
            var email = "admin@gmail.com";
            var admin = await db.AdminAccounts.FirstOrDefaultAsync(a => a.Email == email);

            if (admin == null)
            {
                Console.WriteLine($"Admin not found: {email}");
                return;
            }

            Console.WriteLine($"Admin: {admin.FirstName} {admin.LastName}");
            Console.WriteLine($"Role: {admin.Role}");
            Console.WriteLine($"IsActive: {admin.IsActive}");
            Console.WriteLine($"Permissions: {(admin.Permissions != null ? string.Join(", ", admin.Permissions) : "NULL")}");
            
            var allAdmins = await db.AdminAccounts.ToListAsync();
            Console.WriteLine($"Total admins: {allAdmins.Count}");
            foreach(var a in allAdmins) {
                Console.WriteLine($"- {a.Email} ({a.Role})");
            }
        }
    }
}
