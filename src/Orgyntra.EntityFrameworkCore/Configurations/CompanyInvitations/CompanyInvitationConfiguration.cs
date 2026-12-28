using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Accounts;
using Orgyntra.Entities.CompanyInvitations;
using Orgyntra.Entities.Departments;
using Orgyntra.Entities.Teams;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.CompanyInvitations;

public class CompanyInvitationConfiguration : IEntityTypeConfiguration<CompanyInvitation>
{
    public void Configure(EntityTypeBuilder<CompanyInvitation> builder)
    {
        builder.ToTable("CompanyInvitations");
        builder.ConfigureByConvention();
        builder.Property(x => x.Email).HasMaxLength(AccountConstants.EmailMaxLength);
        builder.Property(x => x.NormalizedEmail).HasMaxLength(AccountConstants.EmailMaxLength);
        builder.Property(x => x.TokenHash).HasMaxLength(64);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedEmail }).IsUnique();
        builder.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.SetNull);
    }
}
