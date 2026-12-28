using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Accounts;
using Orgyntra.Constants.Companies;
using Volo.Abp.Auditing;

namespace Orgyntra.Dtos.Accounts;

public class SignUpInput : EmailTokenInput
{
    [Required]
    [StringLength(CompanyConstants.NameMaxLength, MinimumLength = CompanyConstants.NameMinLength)]
    public string CompanyName { get; set; } = default!;

    [Required]
    [StringLength(AccountConstants.NameMaxLength)]
    public string Name { get; set; } = default!;

    [Required]
    [StringLength(AccountConstants.NameMaxLength)]
    public string Surname { get; set; } = default!;

    [Required]
    [StringLength(AccountConstants.PasswordMaxLength)]
    [DisableAuditing]
    public string Password { get; set; } = default!;
}
