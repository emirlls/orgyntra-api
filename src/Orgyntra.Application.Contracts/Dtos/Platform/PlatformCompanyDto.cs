using System;

namespace Orgyntra.Dtos.Platform;

public class PlatformCompanyDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public DateTime CreationTime { get; set; }

    public int MemberCount { get; set; }
}
