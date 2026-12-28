using System.Collections.Generic;
using System.Threading.Tasks;
using Orgyntra.DomainServices.Responses;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.DomainServices.Companies;

[ExposeServices(typeof(IKnownNames))]
public class MemberNames : IKnownNames, ITransientDependency
{
    private readonly ICompanyMemberRepository _members;
    private readonly ICurrentTenant _currentTenant;

    public MemberNames(ICompanyMemberRepository members, ICurrentTenant currentTenant)
    {
        _members = members;
        _currentTenant = currentTenant;
    }

    public async Task<IReadOnlyCollection<string>> GetAsync() => await _members.GetNameWordsAsync(_currentTenant.GetId());
}
