using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Repositories.PendingResponses;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Orgyntra.BackgroundWork;

/// <summary>
/// Clears deleted answers that were left in the database's files when a survey closed: a transaction running at that
/// moment holds them back, and the database itself does not hurry for a few rows.
/// </summary>
public class DeletedAnswerCleaner : AsyncPeriodicBackgroundWorkerBase
{
    public DeletedAnswerCleaner(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory) : base(timer, serviceScopeFactory)
    {
        Timer.Period = 3_600_000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        using var unitOfWork = workerContext.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        await workerContext.ServiceProvider.GetRequiredService<IPendingResponseRepository>().PurgeDeletedAsync();
        await unitOfWork.CompleteAsync();
    }
}
