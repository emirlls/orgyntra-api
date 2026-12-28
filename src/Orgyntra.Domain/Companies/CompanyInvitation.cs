using System;
using System.Security.Cryptography;
using System.Text;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Companies;

/// <summary>
/// A pending invitation of one address to a company. It is deleted when it is accepted or cancelled, so every row is
/// still open. Only the hash of its link's token is kept: the database alone does not let anyone in.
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
        NormalizedEmail = Normalize(email);
        Role = role;
        DepartmentId = departmentId;
        TeamId = teamId;
    }

    /// <summary>Makes a new link and starts the time again; the link before it stops working.</summary>
    /// <returns>The token of the link, which cannot be read again later.</returns>
    public string IssueToken(DateTime now)
    {
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        TokenHash = Hash(token);
        ExpiresAt = now + Lifetime;
        return token;
    }

    public bool IsExpired(DateTime now) => now >= ExpiresAt;

    public bool IsFor(string email) => NormalizedEmail == Normalize(email);

    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
