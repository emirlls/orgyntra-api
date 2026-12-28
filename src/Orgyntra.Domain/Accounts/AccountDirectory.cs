using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Orgyntra.Accounts;

/// <param name="Email">Also the user name: people sign in with it.</param>
public sealed record NewAccount(string Email, string Password, string Name, string Surname);

/// <summary>One account per person, on the platform side, whatever company is current.</summary>
public class AccountDirectory : DomainService
{
    private readonly IdentityUserManager _users;
    private readonly IOptions<IdentityOptions> _identityOptions;

    public AccountDirectory(IdentityUserManager users, IOptions<IdentityOptions> identityOptions)
    {
        _users = users;
        _identityOptions = identityOptions;
    }

    /// <exception cref="BusinessException">The e-mail address belongs to another account.</exception>
    /// <exception cref="AbpIdentityResultException">The password or address breaks an identity rule.</exception>
    /// <remarks>The caller has made sure that the person reads the mail of this address.</remarks>
    public async Task<IdentityUser> CreateAsync(NewAccount account)
    {
        using (CurrentTenant.Change(null))
        {
            // Loads the password rules from the settings; without it ASP.NET's own defaults apply.
            await _identityOptions.SetAsync();

            var email = account.Email.Trim();
            if (await _users.FindByEmailAsync(email) is not null || await _users.FindByNameAsync(email) is not null)
            {
                throw new BusinessException(ErrorCodes.EmailTaken);
            }

            var user = new IdentityUser(GuidGenerator.Create(), email, email)
            {
                Name = account.Name.Trim(),
                Surname = account.Surname.Trim()
            };
            user.SetEmailConfirmed(true);
            (await _users.CreateAsync(user, account.Password)).CheckErrors();
            return user;
        }
    }

    public async Task<IdentityUser?> FindAsync(string email)
    {
        using (CurrentTenant.Change(null))
        {
            return await _users.FindByEmailAsync(email.Trim());
        }
    }

    /// <exception cref="AbpIdentityResultException">The password breaks an identity rule.</exception>
    public async Task<IdentityUser> ResetPasswordAsync(string email, string password)
    {
        using (CurrentTenant.Change(null))
        {
            await _identityOptions.SetAsync();
            var user = await _users.FindByEmailAsync(email) ?? throw new BusinessException(ErrorCodes.EmailLinkInvalid);
            (await _users.ResetPasswordAsync(user, await _users.GeneratePasswordResetTokenAsync(user), password)).CheckErrors();
            // Someone who forgot the password has often locked the account while trying.
            (await _users.SetLockoutEndDateAsync(user, null)).CheckErrors();
            (await _users.ResetAccessFailedCountAsync(user)).CheckErrors();
            return user;
        }
    }
}
