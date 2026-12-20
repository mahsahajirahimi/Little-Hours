using LittleHours.Domain.Aggregates.Rewards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LittleHours.Infrastructure.Persistence.Configurations;

public sealed class RewardWalletConfiguration
    : IEntityTypeConfiguration<RewardWallet>
{
    public void Configure(EntityTypeBuilder<RewardWallet> builder)
    {
        builder.ToTable("RewardWallets", table =>
        {
            table.HasCheckConstraint(
                "CK_RewardWallets_Balance",
                "\"Balance\" >= 0");

            table.HasCheckConstraint(
                "CK_RewardWallets_SingletonKey",
                "\"SingletonKey\" = 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Balance)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property<int>("SingletonKey")
            .HasDefaultValue(1)
            .IsRequired();

        builder.HasIndex("SingletonKey")
            .IsUnique();

        builder.OwnsMany(x => x.Credits, credits =>
        {
            credits.ToTable("FocusRewardCredits", table =>
            {
                table.HasCheckConstraint(
                    "CK_FocusRewardCredits_Coins",
                    "\"Coins\" > 0");
            });

            credits.WithOwner()
                .HasForeignKey("WalletId");

            credits.HasKey(x => x.FocusSessionId);

            credits.Property(x => x.FocusSessionId)
                .ValueGeneratedNever();

            credits.Property(x => x.Coins)
                .IsRequired();
        });

        builder.Navigation(x => x.Credits)
            .HasField("_credits")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
