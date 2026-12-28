using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.Enums.Surveys;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Repositories.SurveyComments;

public class EfCoreSurveyCommentRepository : EfCoreRepository<OrgyntraDbContext, SurveyComment, Guid>, ISurveyCommentRepository
{
    public EfCoreSurveyCommentRepository(IDbContextProvider<OrgyntraDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task DeleteOfSurveysClosedBeforeAsync(DateTime time, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            var database = await GetDbContextAsync();
            await database.SurveyComments
                .Where(c => database.Surveys.Any(s => s.Id == c.SurveyId && s.Status == SurveyStatus.Closed && s.EndsAt < time))
                .ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
        }
    }
}
