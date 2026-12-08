using Kustbageriet.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kustbageriet.Infrastructure.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasMaxLength(36)
            .ValueGeneratedNever();

        // DateOnly maps to SQL Server 'date'.
        builder.Property(o => o.PickupDate)
            .HasColumnType("date");

        builder.Property(o => o.CreatedAt);

        // The production report filters on PickupDate.
        builder.HasIndex(o => o.PickupDate);

        // Order 1–N OrderItem. OrderItem has no OrderId in the Core model,
        // so the FK is a shadow property to keep the API contract unchanged.
        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(OrderItemConfiguration.OrderIdProperty)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
