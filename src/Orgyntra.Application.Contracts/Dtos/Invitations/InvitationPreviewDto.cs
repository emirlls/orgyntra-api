namespace Orgyntra.Dtos.Invitations;

public class InvitationPreviewDto
{
    public string CompanyName { get; set; } = default!;

    public string Email { get; set; } = default!;

    /// <summary>Whether to sign in or to open an account.</summary>
    public bool HasAccount { get; set; }
}
