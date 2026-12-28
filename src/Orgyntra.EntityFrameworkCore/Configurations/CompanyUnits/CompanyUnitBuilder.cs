using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Constants.Companies;
using Orgyntra.Entities.CompanyUnits;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Orgyntra.Configurations.CompanyUnits;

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
