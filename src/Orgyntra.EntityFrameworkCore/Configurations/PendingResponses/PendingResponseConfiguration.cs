using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.PendingResponses;

public class PendingResponseConfiguration : IEntityTypeConfiguration<PendingResponse>
{
    public void Configure(EntityTypeBuilder<PendingResponse> builder)
    {
        builder.ToTable("PendingResponses");
        builder.ConfigureByConvention();
        builder.Property(x => x.Pseudonym).HasMaxLength(64);
        // One response per person, also when two requests come together.
        builder.HasIndex(x => new { x.SurveyId, x.Pseudonym }).IsUnique();
        builder.HasOne<Survey>().WithMany().HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Cascade);
    }
}
