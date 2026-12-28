using System;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Accounts;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Dtos.Invitations;

public class InvitationInput
{
    [Required]
    [EmailAddress]
    [StringLength(AccountConstants.EmailMaxLength)]
    public string Email { get; set; } = default!;

    [EnumDataType(typeof(CompanyRole))]
    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }

    public Guid? TeamId { get; set; }
}
