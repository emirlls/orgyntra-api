using System;
using System.Threading.Tasks;
using Orgyntra.DomainServices.Audit;
using Orgyntra.Entities.CompanySuspensions;
using Orgyntra.Enums.Audit;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.TenantManagement;

namespace Orgyntra.DomainServices.Companies;

/// <summary>
/// Shuts a company and opens it again. Its surveys still end on time, so answers are not kept longer than promised.
/// </summary>
public class CompanyLock : DomainService
{
    private readonly ITenantRepository _companies;
    private readonly IRepository<CompanySuspension, Guid> _suspensions;
    private readonly AuditTrail _audit;

    public CompanyLock(ITenantRepository companies, IRepository<CompanySuspension, Guid> suspensions, AuditTrail audit)
    {
        _companies = companies;
        _suspensions = suspensions;
        _audit = audit;
    }

    public async Task SuspendAsync(Guid companyId)
    {
        var company = await _companies.GetAsync(companyId, includeDetails: false);
        if (await _suspensions.FindAsync(companyId) is null)
        {
            await _suspensions.InsertAsync(new CompanySuspension(companyId, Clock.Now), autoSave: true);
            await RecordAsync(company, AuditAction.CompanySuspended);
        }
    }

    public async Task ReopenAsync(Guid companyId)
    {
        var company = await _companies.GetAsync(companyId, includeDetails: false);
        if (await _suspensions.FindAsync(companyId) is { } suspension)
        {
            await _suspensions.DeleteAsync(suspension, autoSave: true);
            await RecordAsync(company, AuditAction.CompanyReopened);
        }
    }

    /// <summary>The company sees it in its own log too.</summary>
    private async Task RecordAsync(Tenant company, AuditAction action)
    {
        await _audit.RecordAsync(action, company.Name);
        using (CurrentTenant.Change(company.Id))
        {
            await _audit.RecordAsync(action, company.Name);
        }
    }
}
