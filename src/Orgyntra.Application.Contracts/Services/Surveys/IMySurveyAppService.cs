using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Surveys;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Surveys;

/// <summary>Surveys as a member who was invited sees them.</summary>
public interface IMySurveyAppService : IApplicationService
{
    Task<ListResultDto<MySurveyDto>> GetListAsync();

    Task<MySurveyDetailsDto> GetAsync(Guid id);

    /// <summary>Answers, or replaces one's own answers while the survey is open.</summary>
    Task AnswerAsync(Guid id, AnswersInput input);

    /// <summary>By the invite link, whatever company is current.</summary>
    Task<SurveyJoinedDto> JoinAsync(SurveyJoinInput input);
}
