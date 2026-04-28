using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace NaviDeals.AdminAPI.Helpers;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Categories.AnyAsync()) return;

        // 1. Categories
        var food = new Category { Name = "Food", Icon = "restaurant", Color = "0xFFE57373", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var cafe = new Category { Name = "Cafe", Icon = "local_cafe", Color = "0xFFFFB74D", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var shopCat = new Category { Name = "Shopping", Icon = "shopping_bag", Color = "0xFF64B5F6", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var fuel = new Category { Name = "Fuel", Icon = "local_gas_station", Color = "0xFF81C784", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var pharmacy = new Category { Name = "Pharmacy", Icon = "medical_services", Color = "0xFF4DB6AC", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.Categories.AddRange(food, cafe, shopCat, fuel, pharmacy);
        await db.SaveChangesAsync();

        // 2. Shops
        var s1 = new Shop { Name = "Pizza Hut Downtown", Address = "123 Main St, Mumbai", Latitude = 18.9226, Longitude = 72.8333, CategoryId = food.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var s2 = new Shop { Name = "Starbucks Coffee", Address = "High Street Mall, Pune", Latitude = 18.5204, Longitude = 73.8567, CategoryId = cafe.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var s3 = new Shop { Name = "Saffron Bites", Address = "Satellite Road, Ahmedabad", Latitude = 23.0305, Longitude = 72.5256, CategoryId = food.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var s4 = new Shop { Name = "Ranip Cafe House", Address = "Ranip, Ahmedabad", Latitude = 23.0812, Longitude = 72.5593, CategoryId = cafe.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var s5 = new Shop { Name = "Urban Basket", Address = "CG Road, Ahmedabad", Latitude = 23.0338, Longitude = 72.5574, CategoryId = shopCat.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var s6 = new Shop { Name = "QuickFuel Ranip", Address = "Near Ranip Cross Road, Ahmedabad", Latitude = 23.0842, Longitude = 72.5611, CategoryId = fuel.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        var s7 = new Shop { Name = "MediPlus Pharmacy", Address = "Vastrapur, Ahmedabad", Latitude = 23.0397, Longitude = 72.5298, CategoryId = pharmacy.CategoryId, IsActive = true, IsVerified = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        
        db.Shops.AddRange(s1, s2, s3, s4, s5, s6, s7);
        await db.SaveChangesAsync();

        // 3. Offers
        db.Offers.AddRange(
            new Offer { Title = "50% Off on Large Pizza", Description = "Available on all dine-in orders.", ShopId = s1.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(7), DiscountPercentage = 50, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Offer { Title = "Buy 1 Get 1 Coffee", Description = "On all espressos and lattes.", ShopId = s2.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(3), DiscountPercentage = 100, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Offer { Title = "Gujarati Thali Festival", Description = "Unlimited thali with evening dessert special.", ShopId = s3.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(10), DiscountPercentage = 22, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Offer { Title = "Morning Filter Coffee", Description = "Early bird breakfast and fresh roast coffee.", ShopId = s4.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(5), DiscountPercentage = 18, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Offer { Title = "Weekend Style Sale", Description = "Fashion picks with combo savings on apparel.", ShopId = s5.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(2), DiscountPercentage = 30, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Offer { Title = "Refuel and Save", Description = "Cashback offer on petrol and diesel refills.", ShopId = s6.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(30), DiscountPercentage = 10, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Offer { Title = "Medicine Saver Pack", Description = "Savings on daily medicine and wellness kits.", ShopId = s7.ShopId, Status = OfferStatus.Active, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(15), DiscountPercentage = 14, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        // 4. Tags
        db.Tags.AddRange(
            new Tag { Name = "Pizza", Type = "food", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Tag { Name = "Coffee", Type = "drink", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Tag { Name = "Thali", Type = "food", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Tag { Name = "Fashion", Type = "shopping", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Tag { Name = "Fuel", Type = "service", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Tag { Name = "Medicine", Type = "health", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();
        // 5. Platform Rules (Settings)
        if (!await db.PlatformRules.AnyAsync())
        {
            db.PlatformRules.AddRange(
                new PlatformRule { Key = "siteName", Value = "NaviDeals Admin", Group = "General" },
                new PlatformRule { Key = "supportEmail", Value = "support@navideals.com", Group = "General" },
                new PlatformRule { Key = "maintenanceMode", Value = "false", Group = "General" },
                new PlatformRule { Key = "mfaRequired", Value = "true", Group = "Security" },
                new PlatformRule { Key = "passwordExpiryDays", Value = "90", Group = "Security" },
                new PlatformRule { Key = "sessionTimeoutMinutes", Value = "30", Group = "Security" }
            );
            await db.SaveChangesAsync();
        }
    }
}
