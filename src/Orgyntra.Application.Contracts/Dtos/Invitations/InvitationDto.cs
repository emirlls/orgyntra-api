using System;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Dtos.Invitations;

public class InvitationDto
{
    public Guid Id { get; set; }

    public string Email { get; set; } = default!;

    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }

    public Guid? TeamId { get; set; }

    public DateTime ExpiresAt { get; set; }

    public bool IsExpired { get; set; }
}
