using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Configurations.CompanyUnits;
using Orgyntra.Entities.Teams;

namespace Orgyntra.Configurations.Teams;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder) => builder.ConfigureUnit("Teams");
}
