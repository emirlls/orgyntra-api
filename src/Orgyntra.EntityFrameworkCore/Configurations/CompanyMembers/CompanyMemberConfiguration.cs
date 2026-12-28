using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.Departments;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.CompanyMembers;

public class CompanyMemberConfiguration : IEntityTypeConfiguration<CompanyMember>
{
    public void Configure(EntityTypeBuilder<CompanyMember> builder)
    {
        builder.ToTable("CompanyMembers");
        builder.ConfigureByConvention();
        // One membership per account and company, also when two invitations are accepted at the same moment.
        builder.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
    }
}
