using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Audit;
using Orgyntra.Entities.AuditEntries;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.AuditEntries;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.ConfigureByConvention();
        builder.Property(x => x.Subject).HasMaxLength(AuditConstants.SubjectMaxLength);
        builder.HasIndex(x => new { x.TenantId, x.OccurredAt });
        builder.HasIndex(x => x.OccurredAt);
    }
}
