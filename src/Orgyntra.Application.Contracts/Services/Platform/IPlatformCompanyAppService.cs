using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Platform;

/// <summary>What the platform administrator does with companies: open, shut and count them, never look inside.</summary>
public interface IPlatformCompanyAppService : IApplicationService
{
    Task<PlatformUsageDto> GetUsageAsync();

    Task<PagedResultDto<PlatformCompanyDto>> GetListAsync(PlatformCompanyListInput input);

    /// <summary>The first administrator gets an invitation by mail.</summary>
    Task OpenAsync(PlatformCompanyInput input);

    /// <summary>Again, or to another address, as long as nobody has joined.</summary>
    Task InviteAdminAsync(Guid id, EmailInput input);

    Task SuspendAsync(Guid id);

    Task ReopenAsync(Guid id);
}
