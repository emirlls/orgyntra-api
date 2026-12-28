using System;
using Orgyntra.Constants.Companies;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.CompanyUnits;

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
