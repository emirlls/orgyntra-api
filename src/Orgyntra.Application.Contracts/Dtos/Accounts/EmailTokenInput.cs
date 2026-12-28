using System.ComponentModel.DataAnnotations;
using Volo.Abp.Auditing;

namespace Orgyntra.Dtos.Accounts;

/// <summary>The token of a link from an e-mail; it travels in the body, never in an address that a server would log.</summary>
public class EmailTokenInput
{
    [Required]
    [StringLength(128)]
    [DisableAuditing]
    public string Token { get; set; } = default!;
}
