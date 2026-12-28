namespace Orgyntra.Constants;

/// <summary>Business error codes; their messages are in Localization/Texts under the same keys.</summary>
public static class ErrorCodes
{
    public const string Namespace = "Orgyntra";

    public const string CompanyNameTaken = "Orgyntra:Company:NameTaken";
    public const string CompanyHasMembers = "Orgyntra:Company:HasMembers";
    public const string EmailTaken = "Orgyntra:Account:EmailTaken";
    public const string UnitNameTaken = "Orgyntra:Unit:NameTaken";
    public const string LastAdmin = "Orgyntra:Member:LastAdmin";
    public const string AlreadyMember = "Orgyntra:Member:AlreadyMember";
    public const string AlreadyInvited = "Orgyntra:Invitation:AlreadyInvited";
    public const string InvitationInvalid = "Orgyntra:Invitation:Invalid";
    public const string InvitationForOtherAddress = "Orgyntra:Invitation:OtherAddress";
    public const string EmailLinkInvalid = "Orgyntra:EmailLink:Invalid";
    public const string MailNotSent = "Orgyntra:Mail:NotSent";
    public const string SurveyWrongStatus = "Orgyntra:Survey:WrongStatus";
    public const string SurveyWithoutQuestions = "Orgyntra:Survey:WithoutQuestions";
    public const string SurveyWithoutInvitees = "Orgyntra:Survey:WithoutInvitees";
    public const string SurveyEndNotInFuture = "Orgyntra:Survey:EndNotInFuture";
    public const string QuestionOptionsInvalid = "Orgyntra:Survey:QuestionOptionsInvalid";
    public const string SurveyLinkInvalid = "Orgyntra:Survey:LinkInvalid";
    public const string AnswersInvalid = "Orgyntra:Survey:AnswersInvalid";
    public const string SurveyNotOpen = "Orgyntra:Survey:NotOpen";
    public const string AnalysisWrongStatus = "Orgyntra:Analysis:WrongStatus";
    public const string SignUpClosed = "Orgyntra:SignUp:Closed";
}
