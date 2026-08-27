using EnterpriseCommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseCommerce.Infrastructure.Data.Configurations;

public class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Reason).HasMaxLength(500);

        builder.HasIndex(m => m.InventoryItemId);
        builder.HasIndex(m => m.OccurredAt);

        builder.HasOne(m => m.InventoryItem)
            .WithMany(i => i.Movements)
            .HasForeignKey(m => m.InventoryItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
