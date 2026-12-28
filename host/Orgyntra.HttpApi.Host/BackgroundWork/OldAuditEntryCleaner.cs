using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Repositories.AuditEntries;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Orgyntra.BackgroundWork;

/// <summary>The audit log goes back one year.</summary>
public class OldAuditEntryCleaner : AsyncPeriodicBackgroundWorkerBase
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromDays(365);

    public OldAuditEntryCleaner(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory) : base(timer, serviceScopeFactory)
    {
        Timer.Period = 3_600_000;
    }

    protected override Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext) => CleanAsync(workerContext.ServiceProvider);

    public static async Task CleanAsync(IServiceProvider services)
    {
        using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await services.GetRequiredService<IAuditEntryRepository>()
            .DeleteBeforeAsync(services.GetRequiredService<IClock>().Now - KeptFor);
        await unitOfWork.CompleteAsync();
    }
}
