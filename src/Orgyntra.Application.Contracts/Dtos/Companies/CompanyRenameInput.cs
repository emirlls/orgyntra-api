using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Companies;

namespace Orgyntra.Dtos.Companies;

public class CompanyRenameInput
{
    [Required]
    [StringLength(CompanyConstants.NameMaxLength, MinimumLength = CompanyConstants.NameMinLength)]
    public string Name { get; set; } = default!;
}
