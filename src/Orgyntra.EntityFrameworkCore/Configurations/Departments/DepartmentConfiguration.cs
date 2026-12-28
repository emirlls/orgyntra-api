using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orgyntra.Configurations.CompanyUnits;
using Orgyntra.Entities.Departments;

namespace Orgyntra.Configurations.Departments;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder) => builder.ConfigureUnit("Departments");
}
