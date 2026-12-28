namespace Orgyntra;

/// <summary>Business error codes; their messages are in Localization/Texts under the same keys.</summary>
public static class ErrorCodes
{
    public const string Namespace = "Orgyntra";

    public const string CompanyNameTaken = "Orgyntra:Company:NameTaken";
    public const string EmailTaken = "Orgyntra:Account:EmailTaken";
    public const string UnitNameTaken = "Orgyntra:Unit:NameTaken";
    public const string LastAdmin = "Orgyntra:Member:LastAdmin";
    public const string AlreadyMember = "Orgyntra:Member:AlreadyMember";
    public const string AlreadyInvited = "Orgyntra:Invitation:AlreadyInvited";
    public const string InvitationInvalid = "Orgyntra:Invitation:Invalid";
    public const string InvitationForOtherAddress = "Orgyntra:Invitation:OtherAddress";
    public const string SignUpClosed = "Orgyntra:SignUp:Closed";
}
