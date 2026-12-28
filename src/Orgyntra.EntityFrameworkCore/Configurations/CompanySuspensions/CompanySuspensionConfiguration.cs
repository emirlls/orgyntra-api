using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.CompanySuspensions;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.TenantManagement;

namespace Orgyntra.Configurations.CompanySuspensions;

public class CompanySuspensionConfiguration : IEntityTypeConfiguration<CompanySuspension>
{
    public void Configure(EntityTypeBuilder<CompanySuspension> builder)
    {
        builder.ToTable("CompanySuspensions");
        builder.ConfigureByConvention();
        builder.HasOne<Tenant>().WithOne().HasForeignKey<CompanySuspension>(x => x.Id).OnDelete(DeleteBehavior.Cascade);
    }
}
