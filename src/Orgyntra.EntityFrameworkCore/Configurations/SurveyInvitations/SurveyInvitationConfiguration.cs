using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.SurveyInvitations;
using Orgyntra.Entities.Surveys;
using Orgyntra.Entities.Teams;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.SurveyInvitations;

public class SurveyInvitationConfiguration : IEntityTypeConfiguration<SurveyInvitation>
{
    public void Configure(EntityTypeBuilder<SurveyInvitation> builder)
    {
        builder.ToTable("SurveyInvitations");
        builder.ConfigureByConvention();
        // A member or team is invited once, also when two requests come together.
        builder.HasIndex(x => new { x.SurveyId, x.MemberId }).IsUnique();
        builder.HasIndex(x => new { x.SurveyId, x.TeamId }).IsUnique();
        builder.HasOne<Survey>().WithMany().HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CompanyMember>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Cascade);
    }
}
