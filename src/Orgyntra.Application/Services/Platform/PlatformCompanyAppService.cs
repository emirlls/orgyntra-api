using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.DomainServices.Companies;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Dtos.Platform;
using Orgyntra.Entities.CompanySuspensions;
using Orgyntra.Mailing;
using Orgyntra.Permissions;
using Orgyntra.Repositories.Companies;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.TenantManagement;

namespace Orgyntra.Services.Platform;

[Authorize(OrgyntraPermissions.Platform.Companies)]
public class PlatformCompanyAppService : OrgyntraAppService, IPlatformCompanyAppService
{
    private readonly ITenantRepository _companies;
    private readonly ICompanyUsageRepository _usage;
    private readonly IRepository<CompanySuspension, Guid> _suspensions;
    private readonly CompanyOpener _opener;
    private readonly CompanyDoor _door;
    private readonly CompanyLock _lock;
    private readonly Letters _letters;

    public PlatformCompanyAppService(
        ITenantRepository companies,
        ICompanyUsageRepository usage,
        IRepository<CompanySuspension, Guid> suspensions,
        CompanyOpener opener,
        CompanyDoor door,
        CompanyLock companyLock,
        Letters letters)
    {
        _companies = companies;
        _usage = usage;
        _suspensions = suspensions;
        _opener = opener;
        _door = door;
        _lock = companyLock;
        _letters = letters;
    }

    public async Task<PlatformUsageDto> GetUsageAsync()
    {
        var usage = await _usage.GetTotalAsync();
        return new PlatformUsageDto
        {
            CompanyCount = usage.Companies,
            SuspendedCompanyCount = usage.SuspendedCompanies,
            MemberCount = usage.Members,
            SurveyCount = usage.Surveys,
            ResponseCount = usage.Responses
        };
    }

    public async Task<PagedResultDto<PlatformCompanyDto>> GetListAsync(PlatformCompanyListInput input)
    {
        var total = await _companies.GetCountAsync(input.Filter);
        var companies = await _companies.GetListAsync(nameof(Tenant.Name), input.MaxResultCount, input.SkipCount, input.Filter);
        var ids = companies.Select(c => c.Id).ToList();
        var usage = await _usage.GetAsync(ids);
        var suspensions = (await _suspensions.GetListAsync(s => ids.Contains(s.Id))).ToDictionary(s => s.Id, s => s.SuspendedAt);

        return new PagedResultDto<PlatformCompanyDto>(total, companies.Select(c =>
        {
            var counts = usage.GetValueOrDefault(c.Id) ?? new CompanyUsage(0, 0, 0);
            return new PlatformCompanyDto
            {
                Id = c.Id,
                Name = c.Name,
                CreationTime = c.CreationTime,
                SuspendedAt = suspensions.TryGetValue(c.Id, out var suspendedAt) ? suspendedAt : null,
                MemberCount = counts.Members,
                SurveyCount = counts.Surveys,
                ResponseCount = counts.Responses
            };
        }).ToList());
    }

    public async Task OpenAsync(PlatformCompanyInput input) => await InviteAsync(await _opener.OpenEmptyAsync(input.Name), input.Email);

    public async Task InviteAdminAsync(Guid id, EmailInput input)
        => await InviteAsync(await _companies.GetAsync(id, includeDetails: false), input.Email);

    public Task SuspendAsync(Guid id) => _lock.SuspendAsync(id);

    public Task ReopenAsync(Guid id) => _lock.ReopenAsync(id);

    /// <summary>When the mail is not taken, the error undoes the invitation, and a new company as well.</summary>
    private async Task InviteAsync(Tenant company, string email)
    {
        string token;
        using (CurrentTenant.Change(company.Id))
        {
            (_, token) = await _door.InviteFirstAdminAsync(email);
        }

        await _letters.SendCompanyInvitationAsync(email.Trim(), company.Name, token);
    }
}
