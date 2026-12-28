using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Orgyntra.MultiTenancy;

/// <summary>
/// The only way a request gets into a company: a signed-in account names it in the <c>__tenant</c> header and is an
/// active member of it. Everything else, the platform administrator included, stays outside, where no company data is
/// visible. ABP's own resolvers would believe the header, a cookie or the query string unchecked.
/// </summary>
public class MemberCompanyResolver : TenantResolveContributorBase
{
    public const string Header = "__tenant";

    public override string Name => "MemberCompany";

    public override async Task ResolveAsync(ITenantResolveContext context)
    {
        var services = context.ServiceProvider;
        var requested = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request.Headers[Header].FirstOrDefault();
        if (services.GetRequiredService<ICurrentUser>().Id is not { } userId || !Guid.TryParse(requested, out var companyId))
        {
            return;
        }

        using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var member = await services.GetRequiredService<ICompanyMemberRepository>().FindActiveAsync(companyId, userId);
        await unitOfWork.CompleteAsync();

        if (member is not null)
        {
            context.TenantIdOrName = companyId.ToString();
        }
    }
}
