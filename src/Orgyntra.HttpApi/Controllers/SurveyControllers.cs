using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Surveys;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers;

[Authorize]
[Route(Api + "/surveys")]
public class SurveyController(ISurveyAppService surveys) : OrgyntraController, ISurveyAppService
{
    [HttpGet]
    public Task<PagedResultDto<SurveyListItemDto>> GetListAsync([FromQuery] PagedResultRequestDto input) => surveys.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public Task<SurveyDto> GetAsync(Guid id) => surveys.GetAsync(id);

    [HttpPost]
    public Task<SurveyDto> CreateAsync(SurveyCreateInput input) => surveys.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task<SurveyDto> UpdateAsync(Guid id, SurveyUpdateInput input) => surveys.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task DeleteAsync(Guid id) => surveys.DeleteAsync(id);

    [HttpPost("{id:guid}/publish")]
    public Task PublishAsync(Guid id) => surveys.PublishAsync(id);

    [HttpPut("{id:guid}/end")]
    public Task MoveEndAsync(Guid id, SurveyEndInput input) => surveys.MoveEndAsync(id, input);

    [HttpPost("{id:guid}/close")]
    public Task CloseAsync(Guid id) => surveys.CloseAsync(id);

    [HttpGet("{id:guid}/invitees")]
    public Task<SurveyInviteesDto> GetInviteesAsync(Guid id) => surveys.GetInviteesAsync(id);

    [HttpPost("{id:guid}/invitees")]
    public Task InviteAsync(Guid id, SurveyInviteInput input) => surveys.InviteAsync(id, input);

    [HttpDelete("{id:guid}/invitees/{invitationId:guid}")]
    public Task RemoveInvitationAsync(Guid id, Guid invitationId) => surveys.RemoveInvitationAsync(id, invitationId);

    [HttpPost("{id:guid}/link")]
    public Task RenewLinkAsync(Guid id) => surveys.RenewLinkAsync(id);

    [HttpDelete("{id:guid}/link")]
    public Task RemoveLinkAsync(Guid id) => surveys.RemoveLinkAsync(id);
}

[Authorize]
[Route(Api + "/my-surveys")]
public class MySurveyController(IMySurveyAppService surveys) : OrgyntraController, IMySurveyAppService
{
    [HttpGet]
    public Task<ListResultDto<MySurveyDto>> GetListAsync() => surveys.GetListAsync();

    [HttpGet("{id:guid}")]
    public Task<MySurveyDetailsDto> GetAsync(Guid id) => surveys.GetAsync(id);

    [HttpPut("{id:guid}/answers")]
    public Task AnswerAsync(Guid id, AnswersInput input) => surveys.AnswerAsync(id, input);

    [HttpPost("join")]
    public Task<SurveyJoinedDto> JoinAsync(SurveyJoinInput input) => surveys.JoinAsync(input);
}
