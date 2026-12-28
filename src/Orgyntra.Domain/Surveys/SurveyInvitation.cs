using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Surveys;

public enum SurveyAudience
{
    /// <summary>Every member of the company, those who join later included.</summary>
    Everyone = 1,

    /// <summary>Whoever is in the team at the moment, not only when it was invited.</summary>
    Team = 2,
    Member = 3,

    /// <summary>A member who opened the invite link. Managers see how many there are, never who.</summary>
    Link = 4
}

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
