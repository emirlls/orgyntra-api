using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.SurveySecrets;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.SurveySecrets;

public class SurveySecretConfiguration : IEntityTypeConfiguration<SurveySecret>
{
    public void Configure(EntityTypeBuilder<SurveySecret> builder)
    {
        builder.ToTable("SurveySecrets");
        builder.ConfigureByConvention();
        builder.Property(x => x.ProtectedKey).HasMaxLength(1000);
        builder.HasOne<Survey>().WithOne().HasForeignKey<SurveySecret>(x => x.Id).OnDelete(DeleteBehavior.Cascade);
    }
}
