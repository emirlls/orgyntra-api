using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Companies;
using Orgyntra.Dtos.Accounts;

namespace Orgyntra.Dtos.Platform;

/// <summary>A company and the address of its first administrator.</summary>
public class PlatformCompanyInput : EmailInput
{
    [Required]
    [StringLength(CompanyConstants.NameMaxLength, MinimumLength = CompanyConstants.NameMinLength)]
    public string Name { get; set; } = default!;
}
