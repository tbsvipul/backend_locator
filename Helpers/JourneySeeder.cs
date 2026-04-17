using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace NaviDeals.AdminAPI.Helpers;

public static class JourneySeeder
{
    public static async Task SeedShopsWithTagsAsync(AppDbContext db)
    {
        var shops = await db.Shops.Include(s => s.Category).ToListAsync();
        foreach (var shop in shops)
        {
            var tags = new List<string>();
            if (shop.Category != null) tags.Add(shop.Category.Name);
            
            // Add some random variety for simulation
            if (shop.Name.Contains("Cafe", StringComparison.OrdinalIgnoreCase)) tags.Add("Cafe");
            if (shop.Name.Contains("Pizza", StringComparison.OrdinalIgnoreCase)) tags.Add("Food");
            if (shop.Name.Contains("Market", StringComparison.OrdinalIgnoreCase)) tags.Add("Grocery");
            if (shop.Name.Contains("Hotel", StringComparison.OrdinalIgnoreCase)) tags.Add("Hotel");
            
            shop.TagsJson = JsonSerializer.Serialize(tags);
        }
        await db.SaveChangesAsync();
    }
}
