using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.Teams;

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
