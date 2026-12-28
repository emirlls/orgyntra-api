using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Services.Accounts;

namespace Orgyntra.Controllers.Accounts;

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
