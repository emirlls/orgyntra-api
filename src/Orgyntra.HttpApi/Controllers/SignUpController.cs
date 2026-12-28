using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Accounts;

namespace Orgyntra.Controllers;

[AllowAnonymous]
[Route(Api + "/sign-up")]
public class SignUpController(ISignUpAppService signUp) : OrgyntraController, ISignUpAppService
{
    [HttpGet]
    public Task<SignUpStatusDto> GetStatusAsync() => signUp.GetStatusAsync();

    [HttpPost("request")]
    public Task RequestAsync(EmailInput input) => signUp.RequestAsync(input);

    [HttpPost("preview")]
    public Task<EmailLinkDto> PreviewAsync(EmailTokenInput input) => signUp.PreviewAsync(input);

    [HttpPost]
    public Task<SignUpResultDto> SignUpAsync(SignUpInput input) => signUp.SignUpAsync(input);
}

[AllowAnonymous]
[Route(Api + "/password-reset")]
public class PasswordResetController(IPasswordResetAppService passwordReset) : OrgyntraController, IPasswordResetAppService
{
    [HttpPost("request")]
    public Task RequestAsync(EmailInput input) => passwordReset.RequestAsync(input);

    [HttpPost]
    public Task ResetAsync(PasswordResetInput input) => passwordReset.ResetAsync(input);
}
