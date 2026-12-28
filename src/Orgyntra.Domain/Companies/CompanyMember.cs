using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Companies;

/// <summary>
/// Joins a platform account to a company with one role. Belongs to the identity side: nothing that stores an answer
/// may refer to it.
/// </summary>
public class CompanyMember : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid UserId { get; private set; }

    public CompanyRole Role { get; private set; }

    public bool IsActive { get; private set; }

    protected CompanyMember()
    {
    }

    public CompanyMember(Guid id, Guid tenantId, Guid userId, CompanyRole role) : base(id)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown company role.");
        }

        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Role = role;
        IsActive = true;
    }

    /// <summary>The account stays, but can no longer act in the company.</summary>
    public void Deactivate() => IsActive = false;
}
