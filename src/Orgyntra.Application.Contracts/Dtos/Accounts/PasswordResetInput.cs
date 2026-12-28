using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Accounts;
using Volo.Abp.Auditing;

namespace Orgyntra.Dtos.Accounts;

public class PasswordResetInput : EmailTokenInput
{
    [Required]
    [StringLength(AccountConstants.PasswordMaxLength)]
    [DisableAuditing]
    public string Password { get; set; } = default!;
}
