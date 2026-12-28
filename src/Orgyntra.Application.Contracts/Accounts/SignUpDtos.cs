using System;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Companies;
using Volo.Abp.Auditing;

namespace Orgyntra.Accounts;

public class SignUpStatusDto
{
    public bool IsOpen { get; set; }
}

public class SignUpInput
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
    [EmailAddress]
    [StringLength(AccountConstants.EmailMaxLength)]
    public string Email { get; set; } = default!;

    [Required]
    [StringLength(AccountConstants.PasswordMaxLength)]
    [DisableAuditing]
    public string Password { get; set; } = default!;
}

public class SignUpResultDto
{
    public Guid CompanyId { get; set; }
}
