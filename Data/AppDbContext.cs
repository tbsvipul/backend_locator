using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Helpers;

namespace NaviDeals.AdminAPI.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AdminAccount> AdminAccounts { get; set; } = null!;
    public DbSet<Category> Categories { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<ModerationQueueItem> ModerationQueueItems { get; set; } = null!;
    public DbSet<ErrorLog> ErrorLogs { get; set; } = null!;
    public DbSet<UserReport> UserReports { get; set; } = null!;

    public DbSet<Shop> Shops { get; set; } = null!;
    public DbSet<Tag> Tags { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Keeper> Keepers { get; set; } = null!;
    public DbSet<Offer> Offers { get; set; } = null!;
    public DbSet<Redemption> Redemptions { get; set; } = null!;
    public DbSet<RouteRecord> Routes { get; set; } = null!;
    public DbSet<Favourite> Favourites { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;
    public DbSet<LoyaltyWallet> LoyaltyWallets { get; set; } = null!;
    public DbSet<Notification> Notifications { get; set; } = null!;
    public DbSet<PlatformRule> PlatformRules { get; set; } = null!;
    public DbSet<Journey> Journeys { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public DbSet<MediaAsset> MediaAssets { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Fix for JsonDocument with In-Memory Database
        if (Database.IsInMemory())
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(JsonDocument))
                    {
                        property.SetValueConverter(new ValueConverter<JsonDocument?, string>(
                            v => v == null ? "{}" : v.RootElement.ToString(),
                            v => JsonDocument.Parse(v ?? "{}", default)));
                        
                        // Also clear column type since in-memory doesn't support 'jsonb'
                        property.SetColumnType(null);
                    }
                }
            }
        }
    }
}
