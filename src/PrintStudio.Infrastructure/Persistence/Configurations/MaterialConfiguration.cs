using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Infrastructure.Persistence.Configurations;

internal sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> b)
    {
        b.ToTable("Materials");
        b.HasKey(m => m.Id);
        b.Property(m => m.Id).ValueGeneratedNever();
        b.Property(m => m.Kind).HasConversion<string>().HasMaxLength(10);
        b.Property(m => m.Color).HasMaxLength(30);
        b.Property(m => m.PricePerGram).HasConversion(Converters.Money);
        b.Property(m => m.StockGrams).IsConcurrencyToken();
        b.Property(m => m.ReservedGrams).IsConcurrencyToken();
        b.Ignore(m => m.Events);
    }
}
