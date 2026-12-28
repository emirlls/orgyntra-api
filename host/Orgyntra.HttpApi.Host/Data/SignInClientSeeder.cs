using System.Threading.Tasks;
using OpenIddict.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Orgyntra.Data;

/// <summary>The API's scope and the web client that signs in with e-mail and password.</summary>
public class SignInClientSeeder : IDataSeedContributor, ITransientDependency
{
    private readonly IOpenIddictApplicationManager _clients;
    private readonly IOpenIddictScopeManager _scopes;

    public SignInClientSeeder(IOpenIddictApplicationManager clients, IOpenIddictScopeManager scopes)
    {
        _clients = clients;
        _scopes = scopes;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not null)
        {
            return;
        }

        if (await _scopes.FindByNameAsync(AuthNames.Scope) is null)
        {
            await _scopes.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = AuthNames.Scope,
                DisplayName = "Orgyntra API",
                Resources = { AuthNames.Audience }
            });
        }

        if (await _clients.FindByClientIdAsync(AuthNames.WebClient) is null)
        {
            await _clients.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = AuthNames.WebClient,
                DisplayName = "Orgyntra web client",
                ClientType = OpenIddictConstants.ClientTypes.Public,
                ConsentType = OpenIddictConstants.ConsentTypes.Implicit,
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.Endpoints.Revocation,
                    OpenIddictConstants.Permissions.GrantTypes.Password,
                    OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                    OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OfflineAccess,
                    OpenIddictConstants.Permissions.Prefixes.Scope + AuthNames.Scope
                }
            });
        }
    }
}
