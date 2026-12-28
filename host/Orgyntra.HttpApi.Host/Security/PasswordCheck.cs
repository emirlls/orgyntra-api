using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Orgyntra.Security;

/// <summary>
/// Decides whether an address and a password belong together. Its answer and the time it takes are the same for an
/// unknown address, a wrong password and a locked account, so nobody can find out who has an account.
/// </summary>
public class PasswordCheck : ITransientDependency
{
    private const int Attempts = 5;

    private static readonly IdentityUser Nobody = new(Guid.NewGuid(), "nobody", "nobody@orgyntra.invalid");
    private static string? _nobodysHash;

    private readonly IdentityUserManager _users;
    private readonly SignInManager<IdentityUser> _signIns;
    private readonly IOptions<IdentityOptions> _options;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;

    public PasswordCheck(
        IdentityUserManager users,
        SignInManager<IdentityUser> signIns,
        IOptions<IdentityOptions> options,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant)
    {
        _users = users;
        _signIns = signIns;
        _options = options;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
    }

    /// <returns>The account, or null when it may not sign in.</returns>
    public async Task<IdentityUser?> FindAsync(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        using (_currentTenant.Change(null))
        {
            await _options.SetAsync();
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    // On its own: a wrong password is counted although the request fails.
                    using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
                    var user = await CheckAsync(email.Trim(), password);
                    await unitOfWork.CompleteAsync();
                    return user;
                }
                catch (AbpDbConcurrencyException) when (attempt < Attempts)
                {
                    // Somebody tried the same account at the same moment; count this attempt after that one.
                }
                catch (AbpDbConcurrencyException)
                {
                    return null;
                }
            }
        }
    }

    private async Task<IdentityUser?> CheckAsync(string email, string password)
    {
        if (await _users.FindByEmailAsync(email) is not { } user)
        {
            SpendTime(password);
            return null;
        }

        var result = await _signIns.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.IsLockedOut || result.IsNotAllowed)
        {
            SpendTime(password);
        }

        return result.Succeeded ? user : null;
    }

    private void SpendTime(string password)
    {
        _nobodysHash ??= _users.PasswordHasher.HashPassword(Nobody, Guid.NewGuid().ToString());
        _users.PasswordHasher.VerifyHashedPassword(Nobody, _nobodysHash, password);
    }
}
