using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orgyntra.DomainServices.Surveys;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Orgyntra.BackgroundWork;

/// <summary>Closes surveys whose time is over. Nobody can answer after the end, even before this has run.</summary>
public class SurveyCloser : AsyncPeriodicBackgroundWorkerBase
{
    public SurveyCloser(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory) : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60_000;
    }

    protected override Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext) => CloseDueAsync(workerContext.ServiceProvider);

    public async Task CloseDueAsync(IServiceProvider services)
    {
        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();
        var currentTenant = services.GetRequiredService<ICurrentTenant>();
        var now = services.GetRequiredService<IClock>().Now;

        using var reading = unitOfWorkManager.Begin(requiresNew: true);
        var due = await services.GetRequiredService<ISurveyRepository>().GetDueAsync(now);
        await reading.CompleteAsync();

        foreach (var survey in due)
        {
            try
            {
                using var company = currentTenant.Change(survey.CompanyId);
                using var closing = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                await services.GetRequiredService<SurveyDesk>().CloseAsync(survey.Id);
                await closing.CompleteAsync();
            }
            catch (Exception exception)
            {
                // One that fails must not keep the others open; it is tried again in a minute.
                Logger.LogError(exception, "Survey {SurveyId} could not be closed.", survey.Id);
            }
        }
    }
}
