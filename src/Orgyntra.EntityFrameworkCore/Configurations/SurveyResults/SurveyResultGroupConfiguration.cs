using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Companies;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.SurveyResults;

public class SurveyResultGroupConfiguration : IEntityTypeConfiguration<SurveyResultGroup>
{
    public void Configure(EntityTypeBuilder<SurveyResultGroup> builder)
    {
        builder.ToTable("SurveyResultGroups");
        builder.ConfigureByConvention();
        builder.Property(x => x.Department).HasMaxLength(CompanyUnitConstants.NameMaxLength);
        builder.HasOne<Survey>().WithMany().HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Cascade);
    }
}
