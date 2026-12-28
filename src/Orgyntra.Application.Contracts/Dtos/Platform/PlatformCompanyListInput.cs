using Volo.Abp.Application.Dtos;

namespace Orgyntra.Dtos.Platform;

public class PlatformCompanyListInput : PagedResultRequestDto
{
    public string? Filter { get; set; }
}
