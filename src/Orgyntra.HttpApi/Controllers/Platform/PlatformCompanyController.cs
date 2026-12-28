using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    [HttpGet]
    public Task<PagedResultDto<PlatformCompanyDto>> GetListAsync([FromQuery] PlatformCompanyListInput input) => _companies.GetListAsync(input);
}
