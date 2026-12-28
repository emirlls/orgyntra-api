using System;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Companies;
using Volo.Abp.Auditing;

namespace Orgyntra.Accounts;

public class SignUpStatusDto
{
    public bool IsOpen { get; set; }
}

public class EmailInput
{
    [Required]
    [EmailAddress]
    [StringLength(AccountConstants.EmailMaxLength)]
    public string Email { get; set; } = default!;
}

/// <summary>The token of a link from an e-mail; it travels in the body, never in an address that a server would log.</summary>
public class EmailTokenInput
{
    [Required]
    [StringLength(128)]
    [DisableAuditing]
    public string Token { get; set; } = default!;
}

public class EmailLinkDto
{
    public string Email { get; set; } = default!;
}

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

public class SignUpResultDto
{
    public Guid CompanyId { get; set; }

    public string Email { get; set; } = default!;
}

public class PasswordResetInput : EmailTokenInput
{
    [Required]
    [StringLength(AccountConstants.PasswordMaxLength)]
    [DisableAuditing]
    public string Password { get; set; } = default!;
}
