using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Surveys;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;
using Orgyntra.Permissions;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Application.Dtos;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Services.Surveys;

[Authorize(OrgyntraPermissions.Company.ManageSurveys)]
public class SurveyAppService : OrgyntraAppService, ISurveyAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly SurveyDesk _desk;

    public SurveyAppService(ISurveyRepository surveys, SurveyDesk desk)
    {
        _surveys = surveys;
        _desk = desk;
    }

    public async Task<PagedResultDto<SurveyListItemDto>> GetListAsync(PagedResultRequestDto input)
    {
        var query = await _surveys.GetQueryableAsync();
        return new PagedResultDto<SurveyListItemDto>(
            await _surveys.GetCountAsync(),
            await AsyncExecuter.ToListAsync(query
                .OrderByDescending(s => s.CreatedAt).Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(s => new SurveyListItemDto { Id = s.Id, Title = s.Title, Status = s.Status, EndsAt = s.EndsAt })));
    }

    public async Task<SurveyDto> GetAsync(Guid id) => ToDto(await _surveys.GetAsync(id));

    public async Task<SurveyDto> CreateAsync(SurveyCreateInput input)
    {
        var survey = new Survey(GuidGenerator.Create(), CurrentTenant.GetId(), input.Title, Clock.Now);
        if (input.UseTemplate)
        {
            var turkish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";
            survey.SetQuestions(CompanyPulseTemplate.Questions(turkish), GuidGenerator.Create);
        }

        return ToDto(await _surveys.InsertAsync(survey, autoSave: true));
    }

    public async Task<SurveyDto> UpdateAsync(Guid id, SurveyUpdateInput input)
    {
        var survey = await _surveys.GetAsync(id);
        survey.ConcurrencyStamp = input.ConcurrencyStamp;
        survey.Describe(input.Title, input.Description, input.EndsAt);
        survey.SetQuestions(
            input.Questions.Select(q => new NewQuestion(q.Kind, q.Topic, q.Text, q.IsRequired, q.Options)), GuidGenerator.Create);
        return ToDto(await _surveys.UpdateAsync(survey, autoSave: true));
    }

    public async Task DeleteAsync(Guid id)
    {
        var survey = await _surveys.GetAsync(id);
        survey.Require(SurveyStatus.Draft);
        await _surveys.DeleteAsync(survey);
    }

    public Task PublishAsync(Guid id) => _desk.PublishAsync(id);

    public async Task MoveEndAsync(Guid id, SurveyEndInput input)
    {
        var survey = await _surveys.GetAsync(id);
        survey.MoveEnd(input.EndsAt, Clock.Now);
        await _surveys.UpdateAsync(survey);
    }

    public Task CloseAsync(Guid id) => _desk.CloseAsync(id);

    private static SurveyDto ToDto(Survey survey) => new()
    {
        Id = survey.Id,
        Title = survey.Title,
        Description = survey.Description,
        Status = survey.Status,
        EndsAt = survey.EndsAt,
        ConcurrencyStamp = survey.ConcurrencyStamp,
        Questions = QuestionDtos.From(survey)
    };
}
