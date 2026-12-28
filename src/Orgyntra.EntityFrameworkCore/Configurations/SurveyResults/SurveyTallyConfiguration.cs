using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.SurveyResults;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.SurveyResults;

public class SurveyTallyConfiguration : IEntityTypeConfiguration<SurveyTally>
{
    public void Configure(EntityTypeBuilder<SurveyTally> builder)
    {
        builder.ToTable("SurveyTallies");
        builder.ConfigureByConvention();
        builder.HasOne<SurveyResultGroup>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
    }
}
