using System;
using Orgyntra.Common;
using Orgyntra.Enums.Companies;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.CompanyInvitations;

/// <summary>
/// A pending invitation of one address to a company. It is deleted when it is accepted or cancelled, so every row is
/// still open. Its link is sent to that address and shown to nobody else, so whoever opens it has proven
/// the address.
/// </summary>
public class CompanyInvitation : AggregateRoot<Guid>, IMultiTenant
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid? TenantId { get; private set; }

    public string Email { get; private set; } = default!;

    public string NormalizedEmail { get; private set; } = default!;

    public CompanyRole Role { get; private set; }

    public Guid? DepartmentId { get; private set; }

    public Guid? TeamId { get; private set; }

    public string TokenHash { get; private set; } = default!;

    public DateTime ExpiresAt { get; private set; }

    protected CompanyInvitation()
    {
    }

    public CompanyInvitation(Guid id, Guid tenantId, string email, CompanyRole role, Guid? departmentId, Guid? teamId) : base(id)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown company role.");
        }

        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Email = Check.NotNullOrWhiteSpace(email, nameof(email)).Trim();
        NormalizedEmail = EmailAddresses.Normalize(email);
        Role = role;
        DepartmentId = departmentId;
        TeamId = teamId;
    }

    /// <summary>Makes a new link and starts the time again; the link before it stops working.</summary>
    /// <returns>The token of the link, which cannot be read again later.</returns>
    public string IssueToken(DateTime now)
    {
        var token = SecretToken.Create();
        TokenHash = SecretToken.Hash(token);
        ExpiresAt = now + Lifetime;
        return token;
    }

    public bool IsExpired(DateTime now) => now >= ExpiresAt;

    public bool IsFor(string email) => NormalizedEmail == EmailAddresses.Normalize(email);
}
