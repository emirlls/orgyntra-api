using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Services.Accounts;

namespace Orgyntra.Controllers.Accounts;

/// <summary>The signed-in account; called right after sign-in, without a company.</summary>
[Authorize]
[Route(Api + "/me")]
public class MeController : OrgyntraController, IMeAppService
{
    private readonly IMeAppService _me;

    public MeController(IMeAppService me)
    {
        _me = me;
    }

    [HttpGet]
    public Task<MeDto> GetAsync() => _me.GetAsync();
}
