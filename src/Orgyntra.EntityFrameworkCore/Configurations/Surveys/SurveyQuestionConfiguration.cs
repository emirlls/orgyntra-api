using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Surveys;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.Surveys;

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
