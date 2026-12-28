using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Companies;

/// <summary>A named group of members; its name is used once per company, whatever the case.</summary>
public abstract class CompanyUnit : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public string Name { get; private set; } = default!;

    public string NormalizedName { get; private set; } = default!;

    protected CompanyUnit()
    {
    }

    protected CompanyUnit(Guid id, Guid tenantId, string name) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Rename(name);
    }

    public void Rename(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), CompanyUnitConstants.NameMaxLength).Trim();
        NormalizedName = Normalize(name);
    }

    public static string Normalize(string name) => name.Trim().ToUpperInvariant();
}

/// <summary>Where a member works; one per member, and the only breakdown reports have.</summary>
public class Department : CompanyUnit
{
    protected Department()
    {
    }

    public Department(Guid id, Guid tenantId, string name) : base(id, tenantId, name)
    {
    }
}

/// <summary>A group that can be invited to a survey as a whole; a member can be in several.</summary>
public class Team : CompanyUnit
{
    protected Team()
    {
    }

    public Team(Guid id, Guid tenantId, string name) : base(id, tenantId, name)
    {
    }
}

public class TeamMember : Entity, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid TeamId { get; private set; }

    public Guid MemberId { get; private set; }

    protected TeamMember()
    {
    }

    public TeamMember(Guid tenantId, Guid teamId, Guid memberId)
    {
        TenantId = tenantId;
        TeamId = teamId;
        MemberId = memberId;
    }

    public override object[] GetKeys() => [TeamId, MemberId];
}
