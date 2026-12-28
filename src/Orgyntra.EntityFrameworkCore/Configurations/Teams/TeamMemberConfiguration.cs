using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.Teams;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.Teams;

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");
        builder.ConfigureByConvention();
        builder.HasKey(x => new { x.TeamId, x.MemberId });
        builder.HasIndex(x => x.MemberId);
        builder.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CompanyMember>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Cascade);
    }
}
