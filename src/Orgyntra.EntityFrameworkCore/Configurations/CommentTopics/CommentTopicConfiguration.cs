using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Entities.SurveyResults;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.CommentTopics;

public class CommentTopicConfiguration : IEntityTypeConfiguration<CommentTopic>
{
    public void Configure(EntityTypeBuilder<CommentTopic> builder)
    {
        builder.ToTable("CommentTopics");
        builder.ConfigureByConvention();
        builder.HasIndex(x => x.SurveyId);
        builder.HasIndex(x => new { x.CommentId, x.Topic }).IsUnique();
        builder.HasOne<SurveyComment>().WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}
