using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Companies;
using Orgyntra.Permissions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Orgyntra.Surveys;

public class MySurveyAppService : OrgyntraAppService, IMySurveyAppService
{
    private readonly ISurveyRepository _surveys;
    private readonly ICompanyMemberRepository _members;
    private readonly SurveyDesk _desk;

    public MySurveyAppService(ISurveyRepository surveys, ICompanyMemberRepository members, SurveyDesk desk)
    {
        _surveys = surveys;
        _members = members;
        _desk = desk;
    }

    [Authorize(OrgyntraPermissions.Company.Default)]
    public async Task<ListResultDto<MySurveyDto>> GetListAsync()
    {
        var member = await _members.FindActiveAsync(CurrentTenant.GetId(), CurrentUser.GetId()) ?? throw new AbpAuthorizationException();
        var surveys = await _surveys.GetOpenForAsync(member.Id, Clock.Now);
        return new ListResultDto<MySurveyDto>(surveys
            .Select(s => new MySurveyDto { Id = s.Id, Title = s.Title, Description = s.Description, EndsAt = s.EndsAt!.Value }).ToList());
    }

    [Authorize]
    public async Task<SurveyJoinedDto> JoinAsync(SurveyJoinInput input)
        => new() { CompanyId = await _desk.JoinByLinkAsync(input.Code, CurrentUser.GetId()) };
}
