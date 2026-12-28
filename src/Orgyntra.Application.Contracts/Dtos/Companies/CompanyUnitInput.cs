using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Companies;

namespace Orgyntra.Dtos.Companies;

public class CompanyUnitInput
{
    [Required]
    [StringLength(CompanyUnitConstants.NameMaxLength)]
    public string Name { get; set; } = default!;
}
