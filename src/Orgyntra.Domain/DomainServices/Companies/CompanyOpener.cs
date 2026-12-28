using System;
using System.Threading.Tasks;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Audit;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;

namespace Orgyntra.DomainServices.Companies;

/// <summary>Opens companies (tenants) and renames them.</summary>
public class CompanyOpener : DomainService
{
    private readonly ITenantManager _tenantManager;
    private readonly ITenantRepository _tenants;
    private readonly ITenantNormalizer _normalizer;
    private readonly ICompanyMemberRepository _members;
    private readonly AuditTrail _audit;

    public CompanyOpener(
        ITenantManager tenantManager,
        ITenantRepository tenants,
        ITenantNormalizer normalizer,
        ICompanyMemberRepository members,
        AuditTrail audit)
    {
        _tenantManager = tenantManager;
        _tenants = tenants;
        _normalizer = normalizer;
        _members = members;
        _audit = audit;
    }

    /// <summary>With an existing account as its administrator.</summary>
    public async Task<Tenant> OpenAsync(string name, Guid adminUserId)
    {
        var company = await CreateAsync(name);
        using (CurrentTenant.Change(company.Id, company.Name))
        {
            await _members.InsertAsync(
                new CompanyMember(GuidGenerator.Create(), company.Id, adminUserId, CompanyRole.CompanyAdmin), autoSave: true);
            await _audit.RecordAsync(AuditAction.CompanyOpened, company.Name, actorId: adminUserId);
        }

        return company;
    }

    /// <summary>Without anybody in it; the first administrator is still to be invited.</summary>
    public async Task<Tenant> OpenEmptyAsync(string name)
    {
        var company = await CreateAsync(name);
        await _audit.RecordAsync(AuditAction.CompanyOpened, company.Name);
        return company;
    }

    private async Task<Tenant> CreateAsync(string name)
    {
        name = name.Trim();
        using (CurrentTenant.Change(null))
        {
            await EnsureNameIsFreeAsync(name, null);
            return await _tenants.InsertAsync(await _tenantManager.CreateAsync(name), autoSave: true);
        }
    }

    public async Task<Tenant> RenameAsync(Guid companyId, string name)
    {
        name = name.Trim();
        Tenant company;
        using (CurrentTenant.Change(null))
        {
            company = await _tenants.GetAsync(companyId);
            await EnsureNameIsFreeAsync(name, companyId);
            await _tenantManager.ChangeNameAsync(company, name);
            await _tenants.UpdateAsync(company, autoSave: true);
        }

        await _audit.RecordAsync(AuditAction.CompanyRenamed, name);
        return company;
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
