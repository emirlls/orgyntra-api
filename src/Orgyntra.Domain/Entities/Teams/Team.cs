using System;
using Orgyntra.Entities.CompanyUnits;

namespace Orgyntra.Entities.Teams;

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
