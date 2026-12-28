using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Insights;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.AnalysisRuns;

public class AnalysisRunConfiguration : IEntityTypeConfiguration<AnalysisRun>
{
    public void Configure(EntityTypeBuilder<AnalysisRun> builder)
    {
        builder.ToTable("AnalysisRuns");
        builder.ConfigureByConvention();
        builder.Property(x => x.Model).HasMaxLength(InsightConstants.ModelNameMaxLength);
        builder.Property(x => x.PromptVersion).HasMaxLength(InsightConstants.ModelNameMaxLength);
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        builder.HasOne<Survey>().WithOne().HasForeignKey<AnalysisRun>(x => x.Id).OnDelete(DeleteBehavior.Cascade);
    }
}
