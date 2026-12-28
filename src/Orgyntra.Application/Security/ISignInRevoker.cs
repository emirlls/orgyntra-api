using System;
using System.Threading.Tasks;

namespace Orgyntra.Security;

public interface ISignInRevoker
{
    /// <summary>Ends the account's sessions; a running access token lasts until its hour is over.</summary>
    Task RevokeAsync(Guid userId);
}
