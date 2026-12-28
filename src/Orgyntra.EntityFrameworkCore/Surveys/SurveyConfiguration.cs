using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Companies;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Surveys;

public class SurveyConfiguration : IEntityTypeConfiguration<Survey>
{
    public void Configure(EntityTypeBuilder<Survey> builder)
    {
        builder.ToTable("Surveys");
        builder.ConfigureByConvention();
        builder.Property(x => x.Title).HasMaxLength(SurveyConstants.TitleMaxLength);
        builder.Property(x => x.Description).HasMaxLength(SurveyConstants.DescriptionMaxLength);
        builder.Property(x => x.InviteCode).HasMaxLength(64);
        builder.HasIndex(x => x.InviteCode).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.CreatedAt });
        builder.HasIndex(x => new { x.Status, x.EndsAt });
        builder.HasMany(x => x.Questions).WithOne().HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SurveyQuestionConfiguration : IEntityTypeConfiguration<SurveyQuestion>
{
    public void Configure(EntityTypeBuilder<SurveyQuestion> builder)
    {
        builder.ToTable("SurveyQuestions");
        builder.ConfigureByConvention();
        builder.Property(x => x.Text).HasMaxLength(SurveyConstants.QuestionMaxLength);
        builder.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SurveyQuestionOptionConfiguration : IEntityTypeConfiguration<SurveyQuestionOption>
{
    public void Configure(EntityTypeBuilder<SurveyQuestionOption> builder)
    {
        builder.ToTable("SurveyQuestionOptions");
        builder.ConfigureByConvention();
        builder.Property(x => x.Text).HasMaxLength(SurveyConstants.OptionMaxLength);
    }
}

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
