using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Orgyntra.Security;
using Volo.Abp.DependencyInjection;
using Volo.Abp.OpenIddict.Controllers;

namespace Orgyntra.Controllers;

/// <summary>
/// ABP's sign-in with a password writes the time to the account, so of several at the same moment all but one fail; and
/// its errors tell which accounts exist.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(TokenController), typeof(SignInController))]
public class SignInController : TokenController
{
    private readonly PasswordCheck _passwords;

    public SignInController(PasswordCheck passwords)
    {
        _passwords = passwords;
    }

    protected override async Task<IActionResult> HandlePasswordAsync(OpenIddictRequest request)
    {
        if (await _passwords.FindAsync(request.Username, request.Password) is not { } user)
        {
            return Forbid(
                new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The address or the password is wrong, or there were too many attempts."
                }),
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var principal = await SignInManager.CreateUserPrincipalAsync(user);
        principal.SetScopes(request.GetScopes());
        principal.SetResources(await GetResourcesAsync(request.GetScopes()));
        await OpenIddictClaimsPrincipalManager.HandleAsync(request, principal);
        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
