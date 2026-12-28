using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Companies;
using Orgyntra.Participation;
using Orgyntra.Surveys;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Responses;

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

public class SurveyTallyConfiguration : IEntityTypeConfiguration<SurveyTally>
{
    public void Configure(EntityTypeBuilder<SurveyTally> builder)
    {
        builder.ToTable("SurveyTallies");
        builder.ConfigureByConvention();
        builder.HasOne<SurveyResultGroup>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SurveyCommentConfiguration : IEntityTypeConfiguration<SurveyComment>
{
    public void Configure(EntityTypeBuilder<SurveyComment> builder)
    {
        builder.ToTable("SurveyComments");
        builder.ConfigureByConvention();
        builder.HasOne<Survey>().WithMany().HasForeignKey(x => x.SurveyId).OnDelete(DeleteBehavior.Cascade);
    }
}
