using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Dtos.Audit;
using Orgyntra.Enums.Audit;
using Orgyntra.Permissions;
using Orgyntra.Repositories.AuditEntries;
using Volo.Abp.Application.Dtos;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Services.Audit;

[Authorize]
public class AuditLogAppService : OrgyntraAppService, IAuditLogAppService
{
    private readonly IAuditEntryRepository _entries;

    public AuditLogAppService(IAuditEntryRepository entries)
    {
        _entries = entries;
    }

    [Authorize(OrgyntraPermissions.Company.ViewAuditLog)]
    public Task<PagedResultDto<AuditEntryDto>> GetListAsync(PagedResultRequestDto input) => GetPageAsync(CurrentTenant.GetId(), input);

    [Authorize(OrgyntraPermissions.Platform.ViewAuditLog)]
    public Task<PagedResultDto<AuditEntryDto>> GetPlatformListAsync(PagedResultRequestDto input) => GetPageAsync(null, input);

    private async Task<PagedResultDto<AuditEntryDto>> GetPageAsync(Guid? companyId, PagedResultRequestDto input)
    {
        var (total, page) = await _entries.GetPageAsync(companyId, input.SkipCount, input.MaxResultCount);
        return new PagedResultDto<AuditEntryDto>(total, page.Select(ToDto).ToList());
    }

    private static AuditEntryDto ToDto(AuditLine line)
    {
        var actor = line.ActorId is null ? AuditActor.Automatic : line.ByOutsider ? AuditActor.Platform : AuditActor.Person;
        return new AuditEntryDto
        {
            Id = line.Id,
            OccurredAt = line.OccurredAt,
            Action = line.Action,
            Actor = actor,
            ActorName = actor == AuditActor.Person ? line.ActorName?.Trim() : null,
            Subject = line.Subject,
            Person = line.SubjectUserName?.Trim(),
            Role = line.Role
        };
    }
}
