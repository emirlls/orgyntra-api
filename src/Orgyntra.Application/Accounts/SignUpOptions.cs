namespace Orgyntra.Accounts;

public class SignUpOptions
{
    public const string Section = "SignUp";

    /// <summary>Whether visitors can open a company on their own.</summary>
    public bool IsOpen { get; set; }
}
