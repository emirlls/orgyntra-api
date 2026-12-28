using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OpenIddict.Abstractions;
using Orgyntra.Accounts;
using Volo.Abp.DependencyInjection;

namespace Orgyntra.Security;

public class SignInRevoker : ISignInRevoker, ITransientDependency
{
    private readonly IOpenIddictTokenManager _tokens;

    public SignInRevoker(IOpenIddictTokenManager tokens)
    {
        _tokens = tokens;
    }

    /// <summary>
    /// One by one on purpose: RevokeBySubjectAsync changes the rows but not the cached tokens, and a cached refresh
    /// token would go on working.
    /// </summary>
    public async Task RevokeAsync(Guid userId)
    {
        var valid = new List<object>();
        await foreach (var token in _tokens.FindAsync(userId.ToString(), client: null, OpenIddictConstants.Statuses.Valid, type: null))
        {
            valid.Add(token);
        }

        foreach (var token in valid)
        {
            await _tokens.TryRevokeAsync(token);
        }
    }
}
