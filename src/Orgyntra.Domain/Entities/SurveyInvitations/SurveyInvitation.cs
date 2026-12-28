using System;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Entities.SurveyInvitations;

/// <summary>
/// One way into a survey. It says who may answer, never who did: nothing records that. It has no time either, and a
/// random id, because the order in which people came would be a hint.
/// </summary>
public class SurveyInvitation : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SurveyId { get; private set; }

    public SurveyAudience Audience { get; private set; }

    public Guid? TeamId { get; private set; }

    public Guid? MemberId { get; private set; }

    protected SurveyInvitation()
    {
    }

    private SurveyInvitation(Survey survey, SurveyAudience audience, Guid? teamId, Guid? memberId) : base(Guid.NewGuid())
    {
        TenantId = survey.TenantId;
        SurveyId = survey.Id;
        Audience = audience;
        TeamId = teamId;
        MemberId = memberId;
    }

    public static SurveyInvitation ForEveryone(Survey survey) => new(survey, SurveyAudience.Everyone, null, null);

    public static SurveyInvitation ForTeam(Survey survey, Guid teamId) => new(survey, SurveyAudience.Team, teamId, null);

    public static SurveyInvitation ForMember(Survey survey, Guid memberId) => new(survey, SurveyAudience.Member, null, memberId);

    public static SurveyInvitation ByLink(Survey survey, Guid memberId) => new(survey, SurveyAudience.Link, null, memberId);
}
