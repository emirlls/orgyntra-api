using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Accounts;

namespace Orgyntra.Dtos.Accounts;

public class EmailInput
{
    [Required]
    [EmailAddress]
    [StringLength(AccountConstants.EmailMaxLength)]
    public string Email { get; set; } = default!;
}
