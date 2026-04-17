using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NaviDeals.AdminAPI.Models.Entities;

namespace NaviDeals.AdminAPI.Data.Configurations;

public class LoyaltyWalletConfiguration : IEntityTypeConfiguration<LoyaltyWallet>
{
    public void Configure(EntityTypeBuilder<LoyaltyWallet> builder)
    {
        builder.ToTable("loyalty_wallets");
        builder.HasKey(w => w.WalletId);
        builder.Property(w => w.WalletId).HasColumnName("wallet_id");
    }
}
