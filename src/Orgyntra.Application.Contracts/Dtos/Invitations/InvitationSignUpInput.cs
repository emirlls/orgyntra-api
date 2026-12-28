using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Accounts;
using Orgyntra.Dtos.Accounts;
using Volo.Abp.Auditing;

namespace Orgyntra.Dtos.Invitations;

public class InvitationSignUpInput : EmailTokenInput
{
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
