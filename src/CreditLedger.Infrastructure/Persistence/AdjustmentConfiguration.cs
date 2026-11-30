using CreditLedger.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditLedger.Infrastructure.Persistence;

public class AdjustmentConfiguration : IEntityTypeConfiguration<Adjustment>
{
    public void Configure(EntityTypeBuilder<Adjustment> builder)
    {
        builder.ToTable("Adjustments");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.ExternalAdjustmentId)
            .IsRequired()
            .HasMaxLength(Adjustment.ExternalAdjustmentIdMaxLength);
        
        builder.Property(x => x.CustomerId)
            .IsRequired()
            .HasMaxLength(Adjustment.CustomerIdMaxLength);
        
        builder.Property(x => x.Amount)
            .IsRequired()
            .HasPrecision(18, 2);
        
        builder.Property(x => x.Reason)
            .IsRequired()
            .HasMaxLength(Adjustment.ReasonMaxLength);
        
        builder.Property(x => x.Notes)
            .HasMaxLength(Adjustment.NotesMaxLength);

        builder.Property(x => x.OccurredAt).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasIndex(x => x.ExternalAdjustmentId)
            .IsUnique()
            .HasDatabaseName("UX_Adjustments_ExternalAdjustmentId");

        builder.HasIndex(x => new { x.CustomerId, x.OccurredAt })
            .HasDatabaseName("IX_Adjustments_CustomerId_OccurredAt");
    }
}