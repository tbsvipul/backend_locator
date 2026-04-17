using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Helpers;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;

namespace NaviDeals.AdminAPI.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // Don't run seeder if data exists
        if (await context.Users.AnyAsync(u => u.Email == "customer_demo@test.com"))
        {
            return;
        }

        // 1. Categories
        var foodCategory = new Category { CategoryId = Guid.NewGuid(), Name = "Food & Drink", DisplayOrder = 1, IsActive = true };
        var retailCategory = new Category { CategoryId = Guid.NewGuid(), Name = "Retail", DisplayOrder = 2, IsActive = true };
        var servicesCategory = new Category { CategoryId = Guid.NewGuid(), Name = "Services", DisplayOrder = 3, IsActive = true };
        
        context.Categories.AddRange(foodCategory, retailCategory, servicesCategory);

        // 2. Customers
        var demoCustomer = new User
        {
            UserId = Guid.NewGuid(),
            Email = "customer_demo@test.com",
            PasswordHash = PasswordHelper.HashPassword("Password@123"),
            FirstName = "Demo",
            LastName = "Customer",
            Role = "customer",
            IsActive = true
        };
        context.Users.Add(demoCustomer);

        // 3. Keepers (Business Owners)
        var keeperUser = new User
        {
            UserId = Guid.NewGuid(),
            Email = "keeper_demo@test.com",
            PasswordHash = PasswordHelper.HashPassword("Password@123"),
            FirstName = "Demo",
            LastName = "Keeper",
            Role = "keeper",
            IsActive = true
        };
        context.Users.Add(keeperUser);

        var demoKeeper = new Keeper
        {
            KeeperId = Guid.NewGuid(),
            UserId = keeperUser.UserId,
            BusinessName = "Demo Keeper Enterprise",
            BusinessLicense = "DLC-99000",
            Status = KeeperStatus.Active,
            ApprovedAt = DateTime.UtcNow
        };
        context.Keepers.Add(demoKeeper);

        // 4. Shops
        var demoShop1 = new Shop
        {
            ShopId = Guid.NewGuid(),
            Name = "Demo Pizza Palace",
            Description = "Best pizza in town",
            Address = "123 Main St",
            PhoneNumber = "+1234567890",
            Email = "pizza@demokeeper.com",
            KeeperId = demoKeeper.KeeperId,
            CategoryId = foodCategory.CategoryId,
            IsVerified = true,
            IsActive = true,
            Latitude = 37.7749,
            Longitude = -122.4194
        };
        var demoShop2 = new Shop
        {
            ShopId = Guid.NewGuid(),
            Name = "Demo Electronics",
            Description = "Gadgets and gears",
            Address = "456 Market St",
            KeeperId = demoKeeper.KeeperId,
            CategoryId = retailCategory.CategoryId,
            IsVerified = true,
            IsActive = true,
            Latitude = 37.7849,
            Longitude = -122.4294
        };
        context.Shops.AddRange(demoShop1, demoShop2);

        // 5. Offers
        var demoOffer1 = new Offer
        {
            OfferId = Guid.NewGuid(),
            ShopId = demoShop1.ShopId,
            KeeperId = demoKeeper.KeeperId,
            Title = "20% Off All Pizzas",
            Description = "Get 20% off on your total bill.",
            DiscountPercentage = 20M,
            CategoryId = foodCategory.CategoryId,
            Status = OfferStatus.Active,
            MaxRedemptions = 100,
            CurrentRedemptions = 12,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddMonths(1),
            IsActive = true
        };
        var demoOffer2 = new Offer
        {
            OfferId = Guid.NewGuid(),
            ShopId = demoShop2.ShopId,
            KeeperId = demoKeeper.KeeperId,
            Title = "$50 Off Phones",
            Description = "$50 flat discount on smartphones above $500.",
            DiscountAmount = 50M,
            MinOrderValue = 500M,
            CategoryId = retailCategory.CategoryId,
            Status = OfferStatus.Active,
            MaxRedemptions = 50,
            CurrentRedemptions = 2,
            StartDate = DateTime.UtcNow.AddDays(-5),
            EndDate = DateTime.UtcNow.AddDays(15),
            IsActive = true
        };
        context.Offers.AddRange(demoOffer1, demoOffer2);

        // Commit all changes
        await context.SaveChangesAsync();
    }
}
