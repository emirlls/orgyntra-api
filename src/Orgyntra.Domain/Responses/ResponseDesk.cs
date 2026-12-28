using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Orgyntra.Surveys;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Orgyntra.Responses;

/// <summary>The words that names in the current company are made of, without saying whose they are.</summary>
public interface IKnownNames
{
    Task<IReadOnlyCollection<string>> GetAsync();
}

/// <summary>Keeps answers by pseudonym. This namespace knows no accounts or members, and a test makes sure of it.</summary>
public class ResponseDesk : DomainService
{
    private readonly IPendingResponseRepository _responses;
    private readonly IRepository<SurveyResultGroup, Guid> _groups;
    private readonly IRepository<SurveyTally, Guid> _tallies;
    private readonly IRepository<SurveyComment, Guid> _comments;
    private readonly IKnownNames _names;

    public ResponseDesk(
        IPendingResponseRepository responses,
        IRepository<SurveyResultGroup, Guid> groups,
        IRepository<SurveyTally, Guid> tallies,
        IRepository<SurveyComment, Guid> comments,
        IKnownNames names)
    {
        _responses = responses;
        _groups = groups;
        _tallies = tallies;
        _comments = comments;
        _names = names;
    }

    /// <summary>The first time adds the answers; afterwards they take the place of those before.</summary>
    public async Task AnswerAsync(Survey survey, string pseudonym, Guid? departmentId, IReadOnlyCollection<GivenAnswer> answers)
    {
        if (!survey.IsOpen(Clock.Now))
        {
            throw new BusinessException(ErrorCodes.SurveyNotOpen);
        }

        var sheet = AnswerSheet.Check(survey, answers);
        if (sheet.Any(a => a.Text is not null))
        {
            var names = await _names.GetAsync();
            sheet = sheet.Select(a => a.Text is null ? a : a with { Text = Redactor.Redact(a.Text, names) }).ToList();
        }

        var response = await FindAsync(survey.Id, pseudonym);
        if (response is null)
        {
            response = new PendingResponse(survey.TenantId!.Value, survey.Id, pseudonym);
            response.Answer(sheet, departmentId);
            await _responses.InsertAsync(response, autoSave: true);
        }
        else
        {
            response.Answer(sheet, departmentId);
            await _responses.UpdateAsync(response, autoSave: true);
        }
    }

    public Task<PendingResponse?> FindAsync(Guid surveyId, string pseudonym)
        => _responses.FindAsync(x => x.SurveyId == surveyId && x.Pseudonym == pseudonym);

    public Task<int> CountAsync(Guid surveyId) => _responses.CountAsync(x => x.SurveyId == surveyId);

    /// <summary>Turns the responses into counts and loose comments, and deletes them.</summary>
    /// <param name="departments">Names of the company's departments.</param>
    /// <returns>How many answered.</returns>
    public async Task<int> FinishAsync(Survey survey, IReadOnlyDictionary<Guid, string> departments)
    {
        var companyId = survey.TenantId!.Value;
        var responses = await _responses.GetListAsync(x => x.SurveyId == survey.Id);
        Guid KnownDepartment(PendingResponse r) => r.DepartmentId is { } id && departments.ContainsKey(id) ? id : Guid.Empty;

        var separate = DepartmentGroups.FindSeparate(responses.GroupBy(KnownDepartment).ToDictionary(g => g.Key, g => g.Count()));
        foreach (var members in responses.GroupBy(r => separate.Contains(KnownDepartment(r)) ? KnownDepartment(r) : Guid.Empty))
        {
            var group = new SurveyResultGroup(companyId, survey.Id, departments.GetValueOrDefault(members.Key), members.Count());
            await _groups.InsertAsync(group, autoSave: true);
            await _tallies.InsertManyAsync(members.SelectMany(r => r.GetAnswers())
                .SelectMany(a => a.OptionIds.Select(id => (a.QuestionId, Number: (int?)null, OptionId: (Guid?)id))
                    .Concat(a.Number is null ? [] : [(a.QuestionId, a.Number, (Guid?)null)])
                    .Append((a.QuestionId, null, null)))
                .GroupBy(x => x)
                .Select(x => new SurveyTally(companyId, group.Id, x.Key.QuestionId, x.Key.Number, x.Key.OptionId, x.Count())), autoSave: true);
        }

        // Written in the order of their random ids: neither the table nor its files keep the order they came in.
        await _comments.InsertManyAsync(responses.SelectMany(r => r.GetAnswers()).Where(a => a.Text is not null)
            .Select(a => new SurveyComment(companyId, survey.Id, a.QuestionId, a.Text!)).OrderBy(c => c.Id), autoSave: true);

        await _responses.DeleteAsync(x => x.SurveyId == survey.Id, autoSave: true);
        return responses.Count;
    }
}
