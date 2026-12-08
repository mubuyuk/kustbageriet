using Kustbageriet.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kustbageriet.Infrastructure.Data.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public const string IdProperty = "Id";
    public const string OrderIdProperty = "OrderId";

    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        // Shadow primary key: the Core model has no identity for order items.
        builder.Property<int>(IdProperty)
            .UseIdentityColumn();

        builder.HasKey(IdProperty);

        builder.Property<string>(OrderIdProperty)
            .HasMaxLength(36);

        builder.Property(i => i.ProductId)
            .HasMaxLength(36)
            .IsRequired();

        // OrderItem N–1 Product with a real FK. Products referenced by
        // orders cannot be deleted.
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_OrderItems_Quantity_Positive", "[Quantity] > 0"));
    }
}
