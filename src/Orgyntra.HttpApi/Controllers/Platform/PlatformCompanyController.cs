using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Dtos.Platform;
using Orgyntra.Services.Platform;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Platform;

/// <summary>Companies as the platform administrator sees them.</summary>
[Authorize]
[Route(Api + "/platform/companies")]
public class PlatformCompanyController : OrgyntraController, IPlatformCompanyAppService
{
    private readonly IPlatformCompanyAppService _companies;

    public PlatformCompanyController(IPlatformCompanyAppService companies)
    {
        _companies = companies;
    }

    [HttpGet("usage")]
    public Task<PlatformUsageDto> GetUsageAsync() => _companies.GetUsageAsync();

    [HttpGet]
    public Task<PagedResultDto<PlatformCompanyDto>> GetListAsync([FromQuery] PlatformCompanyListInput input) => _companies.GetListAsync(input);

    [HttpPost]
    public Task OpenAsync(PlatformCompanyInput input) => _companies.OpenAsync(input);

    [HttpPost("{id:guid}/admin-invitation")]
    public Task InviteAdminAsync(Guid id, EmailInput input) => _companies.InviteAdminAsync(id, input);

    [HttpPost("{id:guid}/suspend")]
    public Task SuspendAsync(Guid id) => _companies.SuspendAsync(id);

    [HttpPost("{id:guid}/reopen")]
    public Task ReopenAsync(Guid id) => _companies.ReopenAsync(id);
}
