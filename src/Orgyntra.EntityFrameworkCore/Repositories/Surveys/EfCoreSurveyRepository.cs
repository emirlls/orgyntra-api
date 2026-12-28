using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.Surveys;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Surveys;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Repositories.Surveys;

public class EfCoreSurveyRepository : EfCoreRepository<OrgyntraDbContext, Survey, Guid>, ISurveyRepository
{
    public EfCoreSurveyRepository(IDbContextProvider<OrgyntraDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<Survey>> WithDetailsAsync()
        => (await GetQueryableAsync()).Include(x => x.Questions.OrderBy(q => q.Order)).ThenInclude(x => x.Options.OrderBy(o => o.Order));

    public async Task LockAsync(Guid surveyId, bool exclusive, CancellationToken cancellationToken = default)
    {
        var database = (await GetDbContextAsync()).Database;
        if (database.IsNpgsql())
        {
            await database.ExecuteSqlRawAsync(
                exclusive ? "SELECT 1 FROM surveys WHERE id = {0} FOR UPDATE" : "SELECT 1 FROM surveys WHERE id = {0} FOR SHARE",
                [surveyId], GetCancellationToken(cancellationToken));
        }
    }

    public async Task<int> CountInvitedAsync(Guid surveyId, CancellationToken cancellationToken = default)
        => await InvitedTo(await GetDbContextAsync(), surveyId).CountAsync(GetCancellationToken(cancellationToken));

    public async Task<bool> IsInvitedAsync(Guid surveyId, Guid memberId, CancellationToken cancellationToken = default)
        => await InvitedTo(await GetDbContextAsync(), surveyId).AnyAsync(m => m.Id == memberId, GetCancellationToken(cancellationToken));

    public async Task<List<Survey>> GetOpenForAsync(Guid memberId, DateTime now, CancellationToken cancellationToken = default)
    {
        var database = await GetDbContextAsync();
        return await database.Surveys.AsNoTracking()
            .Where(s => s.Status == SurveyStatus.Published && s.EndsAt > now)
            .Where(s => database.SurveyInvitations.Any(i => i.SurveyId == s.Id
                && (i.Audience == SurveyAudience.Everyone
                    || i.MemberId == memberId
                    || database.TeamMembers.Any(t => t.TeamId == i.TeamId && t.MemberId == memberId))))
            .OrderBy(s => s.EndsAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<Survey?> FindByInviteCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync()).AsNoTracking()
                .FirstOrDefaultAsync(x => x.InviteCode == code, GetCancellationToken(cancellationToken));
        }
    }

    public async Task<List<DueSurvey>> GetDueAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetDbSetAsync())
                .Where(x => x.Status == SurveyStatus.Published && x.EndsAt <= now)
                .Select(x => new DueSurvey(x.Id, x.TenantId!.Value))
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    private static IQueryable<CompanyMember> InvitedTo(OrgyntraDbContext database, Guid surveyId)
        => database.CompanyMembers.Where(m => m.IsActive && database.SurveyInvitations.Any(i => i.SurveyId == surveyId
            && (i.Audience == SurveyAudience.Everyone
                || i.MemberId == m.Id
                || database.TeamMembers.Any(t => t.TeamId == i.TeamId && t.MemberId == m.Id))));
}
