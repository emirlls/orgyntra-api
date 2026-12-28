using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Accounts;

namespace Orgyntra.Controllers;

/// <summary>Opening a company; needs no account.</summary>
[AllowAnonymous]
[Route(Api + "/sign-up")]
public class SignUpController : OrgyntraController, ISignUpAppService
{
    private readonly ISignUpAppService _signUp;

    public SignUpController(ISignUpAppService signUp)
    {
        _signUp = signUp;
    }

    [HttpGet]
    public Task<SignUpStatusDto> GetStatusAsync() => _signUp.GetStatusAsync();

    [HttpPost]
    public Task<SignUpResultDto> SignUpAsync(SignUpInput input) => _signUp.SignUpAsync(input);
}
