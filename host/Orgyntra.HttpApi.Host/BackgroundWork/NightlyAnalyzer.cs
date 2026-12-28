using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Orgyntra.DomainServices.Insights;
using Orgyntra.Insights;
using Orgyntra.Repositories.AnalysisRuns;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Orgyntra.BackgroundWork;

/// <summary>Analyses the written answers of closed surveys at night, one survey after another.</summary>
public class NightlyAnalyzer : AsyncPeriodicBackgroundWorkerBase
{
    private readonly InsightOptions _options;

    public NightlyAnalyzer(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory, IOptions<InsightOptions> options)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60_000;
        _options = options.Value;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var clock = workerContext.ServiceProvider.GetRequiredService<IClock>();
        if (!string.IsNullOrWhiteSpace(_options.ServiceUrl))
        {
            await AnalyzeDueAsync(workerContext.ServiceProvider, () => _options.IsTimeFor(clock.Now), workerContext.CancellationToken);
        }
    }

    public static async Task AnalyzeDueAsync(IServiceProvider services, Func<bool> isTimeLeft, CancellationToken cancellationToken = default)
    {
        if (!isTimeLeft())
        {
            return;
        }

        var currentTenant = services.GetRequiredService<ICurrentTenant>();
        using var reading = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var due = await services.GetRequiredService<IAnalysisRunRepository>()
            .GetDueAsync(services.GetRequiredService<IClock>().Now, cancellationToken);
        await reading.CompleteAsync(cancellationToken);

        foreach (var survey in due)
        {
            using var company = currentTenant.Change(survey.CompanyId);
            await services.GetRequiredService<AnalysisDesk>().AnalyzeAsync(survey.Id, isTimeLeft, cancellationToken);
        }
    }
}
