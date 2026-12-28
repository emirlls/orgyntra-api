using System;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.Entities.SurveyResults;
using Volo.Abp.Domain.Repositories;

namespace Orgyntra.Repositories.SurveyComments;

public interface ISurveyCommentRepository : IRepository<SurveyComment, Guid>
{
    /// <summary>In every company, and with them the topics they were sorted into.</summary>
    Task DeleteOfSurveysClosedBeforeAsync(DateTime time, CancellationToken cancellationToken = default);
}
