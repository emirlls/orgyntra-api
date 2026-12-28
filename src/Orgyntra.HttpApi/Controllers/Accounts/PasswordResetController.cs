using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Services.Accounts;

namespace Orgyntra.Controllers.Accounts;

[AllowAnonymous]
[Route(Api + "/password-reset")]
public class PasswordResetController(IPasswordResetAppService passwordReset) : OrgyntraController, IPasswordResetAppService
{
    [HttpPost("request")]
    public Task RequestAsync(EmailInput input) => passwordReset.RequestAsync(input);

    [HttpPost]
    public Task ResetAsync(PasswordResetInput input) => passwordReset.ResetAsync(input);
}
