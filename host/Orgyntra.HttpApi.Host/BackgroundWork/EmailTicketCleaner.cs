using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.DomainServices.Accounts;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Orgyntra.BackgroundWork;

public class EmailTicketCleaner : AsyncPeriodicBackgroundWorkerBase
{
    public EmailTicketCleaner(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory) : base(timer, serviceScopeFactory)
    {
        Timer.Period = 3_600_000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        using var unitOfWork = workerContext.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await workerContext.ServiceProvider.GetRequiredService<EmailTickets>().DeleteExpiredAsync();
        await unitOfWork.CompleteAsync();
    }
}
