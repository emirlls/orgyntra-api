using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Surveys;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.Surveys;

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
