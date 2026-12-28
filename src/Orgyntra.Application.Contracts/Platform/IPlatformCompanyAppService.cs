using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Platform;

/// <summary>Numbers about companies for the platform administrator, never their content.</summary>
public interface IPlatformCompanyAppService : IApplicationService
{
    Task<PagedResultDto<PlatformCompanyDto>> GetListAsync(PlatformCompanyListInput input);
}

public class PlatformCompanyListInput : PagedResultRequestDto
{
    public string? Filter { get; set; }
}

public class PlatformCompanyDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = default!;

    public DateTime CreationTime { get; set; }

    public int MemberCount { get; set; }
}
