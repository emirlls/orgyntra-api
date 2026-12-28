using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Companies;

/// <summary>The queries below name their company or account, so they work whatever company is current.</summary>
public interface ICompanyMemberRepository : IRepository<CompanyMember, Guid>
{
    Task<CompanyMember?> FindActiveAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default);

    Task<List<CompanyMember>> GetActiveOfUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Active members per company; companies without any are left out.</summary>
    Task<Dictionary<Guid, int>> CountActiveAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);
}
