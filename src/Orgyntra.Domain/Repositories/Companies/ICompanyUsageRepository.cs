using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Orgyntra.Repositories.Companies;

/// <summary>Counts across companies for the platform; nothing else about them can be read here.</summary>
public interface ICompanyUsageRepository
{
    /// <summary>Companies that have nothing to count are left out.</summary>
    Task<Dictionary<Guid, CompanyUsage>> GetAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);

    Task<PlatformUsage> GetTotalAsync(CancellationToken cancellationToken = default);
}
