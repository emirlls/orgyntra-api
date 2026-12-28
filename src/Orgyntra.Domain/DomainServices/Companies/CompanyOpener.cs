using System;
using System.Threading.Tasks;
using Orgyntra.Constants;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Enums.Companies;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;

namespace Orgyntra.DomainServices.Companies;

/// <summary>Opens a company (a tenant) with an existing account as its administrator, and renames it.</summary>
public class CompanyOpener : DomainService
{
    private readonly ITenantManager _tenantManager;
    private readonly ITenantRepository _tenants;
    private readonly ITenantNormalizer _normalizer;
    private readonly ICompanyMemberRepository _members;

    public CompanyOpener(
        ITenantManager tenantManager,
        ITenantRepository tenants,
        ITenantNormalizer normalizer,
        ICompanyMemberRepository members)
    {
        _tenantManager = tenantManager;
        _tenants = tenants;
        _normalizer = normalizer;
        _members = members;
    }

    public async Task<Tenant> OpenAsync(string name, Guid adminUserId)
    {
        name = name.Trim();
        Tenant company;
        using (CurrentTenant.Change(null))
        {
            await EnsureNameIsFreeAsync(name, null);
            company = await _tenants.InsertAsync(await _tenantManager.CreateAsync(name), autoSave: true);
        }

        using (CurrentTenant.Change(company.Id, company.Name))
        {
            await _members.InsertAsync(
                new CompanyMember(GuidGenerator.Create(), company.Id, adminUserId, CompanyRole.CompanyAdmin), autoSave: true);
        }

        return company;
    }

    public async Task<Tenant> RenameAsync(Guid companyId, string name)
    {
        name = name.Trim();
        using (CurrentTenant.Change(null))
        {
            var company = await _tenants.GetAsync(companyId);
            await EnsureNameIsFreeAsync(name, companyId);
            await _tenantManager.ChangeNameAsync(company, name);
            return await _tenants.UpdateAsync(company, autoSave: true);
        }
    }

    private async Task EnsureNameIsFreeAsync(string name, Guid? ownId)
    {
        var existing = await _tenants.FindByNameAsync(_normalizer.NormalizeName(name)!, includeDetails: false);
        if (existing is not null && existing.Id != ownId)
        {
            throw new BusinessException(ErrorCodes.CompanyNameTaken);
        }
    }
}
