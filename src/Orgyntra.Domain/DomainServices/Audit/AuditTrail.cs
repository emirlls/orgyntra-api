using System;
using System.Threading.Tasks;
using Orgyntra.Entities.AuditEntries;
using Orgyntra.Enums.Audit;
using Orgyntra.Enums.Companies;
using Orgyntra.Repositories.AuditEntries;
using Volo.Abp.Domain.Services;
using Volo.Abp.Users;

namespace Orgyntra.DomainServices.Audit;

/// <summary>
/// Writes down administrative actions in the transaction of the action itself: one is not kept without the other.
/// Opening, joining or answering a survey is never written down; it would show who took part and when.
/// </summary>
public class AuditTrail : DomainService
{
    private readonly IAuditEntryRepository _entries;
    private readonly ICurrentUser _currentUser;

    public AuditTrail(IAuditEntryRepository entries, ICurrentUser currentUser)
    {
        _entries = entries;
        _currentUser = currentUser;
    }

    /// <param name="action">What was done.</param>
    /// <param name="subject">The name of what it was done to; never the text of an answer or a theme.</param>
    /// <param name="subjectUserId">The account it was done to.</param>
    /// <param name="role">The role that was given.</param>
    /// <param name="actorId">Who did it, when that is not the signed-in account.</param>
    public Task RecordAsync(
        AuditAction action, string? subject = null, Guid? subjectUserId = null, CompanyRole? role = null, Guid? actorId = null)
        => _entries.InsertAsync(new AuditEntry(
            GuidGenerator.Create(), CurrentTenant.Id, Clock.Now, action, actorId ?? _currentUser.Id, subject, subjectUserId, role));
}
