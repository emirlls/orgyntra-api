using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Orgyntra.MultiTenancy;

/// <summary>
/// ABP decides from the user's claims, not from the current company, whether company permissions apply at all. Tokens
/// name no company because an account can belong to several, so the one <see cref="MemberCompanyResolver"/> accepted
/// for this request is added here.
/// </summary>
public class CompanyClaimMiddleware : IMiddleware, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;

    public CompanyClaimMiddleware(ICurrentTenant currentTenant)
    {
        _currentTenant = currentTenant;
    }

    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (_currentTenant.Id is { } companyId)
        {
            context.User.AddIdentity(new ClaimsIdentity([new Claim(AbpClaimTypes.TenantId, companyId.ToString())]));
        }

        return next(context);
    }
}
