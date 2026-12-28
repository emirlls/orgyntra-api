using System;
using Volo.Abp.Domain.Entities;

namespace Orgyntra.Entities.CompanySuspensions;

/// <summary>While it exists nobody gets into the company; its data stays. Its id is the company's.</summary>
public class CompanySuspension : AggregateRoot<Guid>
{
    public DateTime SuspendedAt { get; private set; }

    protected CompanySuspension()
    {
    }

    public CompanySuspension(Guid companyId, DateTime suspendedAt) : base(companyId)
    {
        SuspendedAt = suspendedAt;
    }
}
