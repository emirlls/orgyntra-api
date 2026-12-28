using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Insights;
using Orgyntra.Entities.InsightThemes;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.InsightThemes;

public class InsightThemeConfiguration : IEntityTypeConfiguration<InsightTheme>
{
    public void Configure(EntityTypeBuilder<InsightTheme> builder)
    {
        builder.ToTable("InsightThemes");
        builder.ConfigureByConvention();
        builder.Property(x => x.Title).HasMaxLength(InsightConstants.ThemeTitleMaxLength);
        builder.Property(x => x.Summary).HasMaxLength(InsightConstants.ThemeSummaryMaxLength);
        builder.HasIndex(x => new { x.SurveyId, x.Topic, x.Sentiment }).IsUnique();
        builder.HasOne<Survey>().WithMany().HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Cascade);
    }
}
