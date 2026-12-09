using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintStudio.Infrastructure.Production;
namespace PrintStudio.Infrastructure.Persistence.Configurations;

internal sealed class PrintQueueConfiguration : IEntityTypeConfiguration<PrintQueueEntry>
{
    public void Configure(EntityTypeBuilder<PrintQueueEntry> b)
    {
        b.ToTable("PrintQueue");
        b.HasKey(e => e.OrderId);
    }
}
