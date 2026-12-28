using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Accounts;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Companies;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder) => builder.ConfigureUnit("Departments");
}

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder) => builder.ConfigureUnit("Teams");
}

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");
        builder.ConfigureByConvention();
        builder.HasKey(x => new { x.TeamId, x.MemberId });
        builder.HasIndex(x => x.MemberId);
        builder.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CompanyMember>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CompanyInvitationConfiguration : IEntityTypeConfiguration<CompanyInvitation>
{
    public void Configure(EntityTypeBuilder<CompanyInvitation> builder)
    {
        builder.ToTable("CompanyInvitations");
        builder.ConfigureByConvention();
        builder.Property(x => x.Email).HasMaxLength(AccountConstants.EmailMaxLength);
        builder.Property(x => x.NormalizedEmail).HasMaxLength(AccountConstants.EmailMaxLength);
        builder.Property(x => x.TokenHash).HasMaxLength(64);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedEmail }).IsUnique();
        builder.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal static class CompanyUnitBuilder
{
    public static void ConfigureUnit<TUnit>(this EntityTypeBuilder<TUnit> builder, string table) where TUnit : CompanyUnit
    {
        builder.ToTable(table);
        builder.ConfigureByConvention();
        builder.Property(x => x.Name).HasMaxLength(CompanyUnitConstants.NameMaxLength);
        builder.Property(x => x.NormalizedName).HasMaxLength(CompanyUnitConstants.NameMaxLength);
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).IsUnique();
    }
}
