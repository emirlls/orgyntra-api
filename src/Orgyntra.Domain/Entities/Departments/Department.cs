using System;
using Orgyntra.Entities.CompanyUnits;

namespace Orgyntra.Entities.Departments;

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
