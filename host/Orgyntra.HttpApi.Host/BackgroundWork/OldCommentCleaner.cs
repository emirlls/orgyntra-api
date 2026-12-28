using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Repositories.SurveyComments;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Orgyntra.BackgroundWork;

/// <summary>Written answers are needed only to find their themes. What was published stays.</summary>
public class OldCommentCleaner : AsyncPeriodicBackgroundWorkerBase
{
    private static readonly TimeSpan KeptFor = TimeSpan.FromDays(90);

    public OldCommentCleaner(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory) : base(timer, serviceScopeFactory)
    {
        Timer.Period = 3_600_000;
    }

    protected override Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext) => CleanAsync(workerContext.ServiceProvider);

    public static async Task CleanAsync(IServiceProvider services)
    {
        using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await services.GetRequiredService<ISurveyCommentRepository>()
            .DeleteOfSurveysClosedBeforeAsync(services.GetRequiredService<IClock>().Now - KeptFor);
        await unitOfWork.CompleteAsync();
    }
}
