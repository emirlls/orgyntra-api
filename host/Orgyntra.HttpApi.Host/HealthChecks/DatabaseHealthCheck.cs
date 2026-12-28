using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Orgyntra.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Uow;

namespace Orgyntra.HealthChecks;

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDbContextProvider<OrgyntraDbContext> _dbContextProvider;

    public DatabaseHealthCheck(IUnitOfWorkManager unitOfWorkManager, IDbContextProvider<OrgyntraDbContext> dbContextProvider)
    {
        _unitOfWorkManager = unitOfWorkManager;
        _dbContextProvider = dbContextProvider;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        var database = (await _dbContextProvider.GetDbContextAsync()).Database;
        return await database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The database does not answer.");
    }
}
