using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Insights;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Insights;

/// <summary>A person decides about each theme; the comments behind it are shown to nobody.</summary>
public interface IThemeAppService : IApplicationService
{
    Task<ThemeReviewDto> GetReviewAsync(Guid surveyId);

    /// <summary>Publishes the text as it is given here, changed or not.</summary>
    Task PublishAsync(Guid id, ThemeTextInput input);

    Task RejectAsync(Guid id);

    /// <summary>Only after the analysis has failed; it runs the next night.</summary>
    Task RestartAnalysisAsync(Guid surveyId);
}
