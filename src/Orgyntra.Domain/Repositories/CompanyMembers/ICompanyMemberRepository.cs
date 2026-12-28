using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Entities.CompanyMembers;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Repositories.CompanyMembers;

/// <summary>The queries below name their company or account, so they work whatever company is current.</summary>
public interface ICompanyMemberRepository : IRepository<CompanyMember, Guid>
{
    Task<CompanyMember?> FindActiveAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default);

    Task<List<CompanyMember>> GetActiveOfUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Active or not.</summary>
    Task<CompanyMember?> FindOfUserAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default);

    Task<bool> HasOtherAdminAsync(Guid companyId, Guid memberId, CancellationToken cancellationToken = default);

    /// <summary>Active members by name, one page of them, and how many there are in all.</summary>
    Task<(int Total, List<MemberProfile> Page)> GetProfilesAsync(
        Guid companyId, MemberFilter filter, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Each word of the first names and surnames, of those who left as well.</summary>
    Task<List<string>> GetNameWordsAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Active members per company; companies without any are left out.</summary>
    Task<Dictionary<Guid, int>> CountActiveAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);
}
