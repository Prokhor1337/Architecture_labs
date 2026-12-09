using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Infrastructure.Persistence.Configurations;

internal sealed class PrintOrderConfiguration : IEntityTypeConfiguration<PrintOrder>
{
    public void Configure(EntityTypeBuilder<PrintOrder> b)
    {
        b.ToTable("Orders");
        b.HasKey(o => o.Id);
        b.Property(o => o.Id).ValueGeneratedNever();
        b.Property(o => o.Customer).HasConversion(Converters.Email).HasMaxLength(100);
        b.Property(o => o.PlacedAt);
        b.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
        b.Ignore(o => o.Events);

        b.OwnsOne(o => o.AppliedDiscount, d =>
        {
            d.Property(x => x.Name).HasColumnName("DiscountName").HasMaxLength(60);
            d.Property(x => x.Amount).HasColumnName("DiscountAmount").HasConversion(Converters.Money);
        });

        b.OwnsMany(o => o.Lines, l =>
        {
            l.ToTable("OrderLines");
            l.WithOwner().HasForeignKey("OrderId");
            l.HasKey(x => x.Id);
            l.Property(x => x.Id).ValueGeneratedNever();
            l.Property(x => x.Model).HasColumnName("ModelFile").HasConversion(Converters.ModelFile).HasMaxLength(100);
            l.Property(x => x.MaterialId);
            l.Property(x => x.MaterialTitle).HasMaxLength(50);
            l.Property(x => x.GramsPerPiece);
            l.Property(x => x.Quantity);
            l.Property(x => x.PricePerGram).HasConversion(Converters.Money);
        });
        b.Navigation(o => o.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
