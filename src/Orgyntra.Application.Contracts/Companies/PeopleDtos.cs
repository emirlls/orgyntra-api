using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Accounts;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;

namespace Orgyntra.Companies;

/// <summary>A department or a team.</summary>
public class CompanyUnitDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public int MemberCount { get; set; }
}

public class CompanyUnitInput
{
    [Required]
    [StringLength(CompanyUnitConstants.NameMaxLength)]
    public string Name { get; set; } = default!;
}

public class TeamMembersInput
{
    [Required]
    [MinLength(1)]
    [MaxLength(500)]
    public List<Guid> MemberIds { get; set; } = [];
}

public class MemberListInput : PagedResultRequestDto
{
    public string? Filter { get; set; }

    public Guid? DepartmentId { get; set; }

    public Guid? TeamId { get; set; }
}

public class MemberDto
{
    public Guid Id { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string Email { get; set; } = default!;

    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }

    public List<Guid> TeamIds { get; set; } = [];
}

public class MemberUpdateInput
{
    [EnumDataType(typeof(CompanyRole))]
    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }
}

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

public class InvitationDto
{
    public Guid Id { get; set; }

    public string Email { get; set; } = default!;

    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }

    public Guid? TeamId { get; set; }

    public DateTime ExpiresAt { get; set; }

    public bool IsExpired { get; set; }
}

/// <summary>Given once, when the link is made; the token cannot be read again.</summary>
public class InvitationLinkDto
{
    public Guid Id { get; set; }

    public string Token { get; set; } = default!;

    public DateTime ExpiresAt { get; set; }
}

/// <summary>The token travels in the body, never in an address that a server would log.</summary>
public class InvitationTokenInput
{
    [Required]
    [StringLength(128)]
    [DisableAuditing]
    public string Token { get; set; } = default!;
}

public class InvitationPreviewDto
{
    public string CompanyName { get; set; } = default!;

    public string Email { get; set; } = default!;

    /// <summary>Whether to sign in or to open an account.</summary>
    public bool HasAccount { get; set; }
}

public class InvitationSignUpInput : InvitationTokenInput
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

public class InvitationAcceptedDto
{
    public Guid CompanyId { get; set; }
}
