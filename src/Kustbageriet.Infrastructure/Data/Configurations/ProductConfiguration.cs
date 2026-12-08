using Kustbageriet.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kustbageriet.Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasMaxLength(36)
            .ValueGeneratedNever();

        builder.Property(p => p.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.Price)
            .HasPrecision(10, 2);

        builder.HasData(
            new Product { Id = "1", Name = "Surdegsbröd", Price = 55m },
            new Product { Id = "2", Name = "Kanelbulle", Price = 25m },
            new Product { Id = "3", Name = "Chokladtårta", Price = 249m });
    }
}
