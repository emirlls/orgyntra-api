namespace Orgyntra.Enums.Audit;

/// <summary>What was done. Values are stored; never renumber them.</summary>
public enum AuditAction
{
    CompanyOpened = 1,
    CompanyRenamed = 2,
    CompanySuspended = 3,
    CompanyReopened = 4,

    MemberInvited = 10,
    InvitationResent = 11,
    InvitationCancelled = 12,
    MemberJoined = 13,
    MemberRoleChanged = 14,
    MemberMoved = 15,
    MemberRemoved = 16,

    DepartmentCreated = 20,
    DepartmentRenamed = 21,
    DepartmentDeleted = 22,
    TeamCreated = 23,
    TeamRenamed = 24,
    TeamDeleted = 25,
    TeamMembersAdded = 26,
    TeamMemberRemoved = 27,

    SurveyCreated = 30,
    SurveyDeleted = 31,
    SurveyInviteesAdded = 32,
    SurveyInviteeRemoved = 33,
    SurveyLinkRenewed = 34,
    SurveyLinkRemoved = 35,
    SurveyPublished = 36,
    SurveyEndMoved = 37,
    SurveyClosed = 38,

    ThemePublished = 40,
    ThemeRejected = 41,
    AnalysisRestarted = 42
}
