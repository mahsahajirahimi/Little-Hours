using LittleHours.Domain.Aggregates.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LittleHours.Infrastructure.Persistence.Configurations;

public sealed class RoomProfileConfiguration
    : IEntityTypeConfiguration<RoomProfile>
{
    public void Configure(EntityTypeBuilder<RoomProfile> builder)
    {
        builder.ToTable("RoomProfiles", table =>
        {
            table.HasCheckConstraint(
                "CK_RoomProfiles_SingletonKey",
                "\"SingletonKey\" = 1");
        });

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.Id)
            .ValueGeneratedNever();

        builder.Property<int>("SingletonKey")
            .HasDefaultValue(1)
            .IsRequired();

        builder.HasIndex("SingletonKey")
            .IsUnique();

        builder.OwnsMany(profile => profile.Items, items =>
        {
            items.ToTable("RoomInventoryItems");

            items.WithOwner()
                .HasForeignKey("RoomProfileId");

            items.Property<Guid>("RoomProfileId");

            items.HasKey(
                "RoomProfileId",
                nameof(RoomInventoryItem.ItemId));

            items.Property(item => item.ItemId)
                .ValueGeneratedNever();

            items.Property(item => item.Slot)
                .HasConversion<int>()
                .IsRequired();

            items.Property(item => item.IsEquipped)
                .IsRequired();
        });

        builder.Navigation(profile => profile.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
