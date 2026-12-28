using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Surveys;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.Surveys;

public class SurveyQuestionOptionConfiguration : IEntityTypeConfiguration<SurveyQuestionOption>
{
    public void Configure(EntityTypeBuilder<SurveyQuestionOption> builder)
    {
        builder.ToTable("SurveyQuestionOptions");
        builder.ConfigureByConvention();
        builder.Property(x => x.Text).HasMaxLength(SurveyConstants.OptionMaxLength);
    }
}
