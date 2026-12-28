using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Orgyntra.Companies;
using Orgyntra.Surveys;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Participation;

/// <summary>All that the answers' side learns about a person.</summary>
public sealed record Participant(string Pseudonym, Guid? DepartmentId);

/// <summary>
/// The only place that knows both the account and the pseudonym its answers are stored under. It says who may answer
/// and never writes down who did.
/// </summary>
public class ParticipationDesk : DomainService
{
    private readonly ISurveyRepository _surveys;
    private readonly ICompanyMemberRepository _members;
    private readonly IRepository<SurveySecret, Guid> _secrets;
    private readonly ISecretProtector _protector;

    public ParticipationDesk(
        ISurveyRepository surveys, ICompanyMemberRepository members, IRepository<SurveySecret, Guid> secrets, ISecretProtector protector)
    {
        _surveys = surveys;
        _members = members;
        _secrets = secrets;
        _protector = protector;
    }

    /// <exception cref="EntityNotFoundException">The account is not invited to the survey.</exception>
    public async Task<Participant> AdmitAsync(Guid surveyId, Guid userId)
    {
        var member = await _members.FindActiveAsync(CurrentTenant.GetId(), userId);
        if (member is null || !await _surveys.IsInvitedAsync(surveyId, member.Id))
        {
            throw new EntityNotFoundException(typeof(Survey), surveyId);
        }

        return new Participant(await GetPseudonymAsync(surveyId, userId), member.DepartmentId);
    }

    /// <summary>The same for an account every time, and different in every survey.</summary>
    public async Task<string> GetPseudonymAsync(Guid surveyId, Guid userId)
    {
        var secret = _protector.Unprotect((await _secrets.GetAsync(surveyId)).ProtectedKey);
        return Convert.ToHexStringLower(HMACSHA256.HashData(secret, userId.ToByteArray()));
    }

    public Task CreateSecretAsync(Guid surveyId) => _secrets.InsertAsync(
        new SurveySecret(surveyId, CurrentTenant.GetId(), _protector.Protect(RandomNumberGenerator.GetBytes(32))), autoSave: true);

    public Task ForgetSecretAsync(Guid surveyId) => _secrets.DeleteAsync(surveyId, autoSave: true);
}
