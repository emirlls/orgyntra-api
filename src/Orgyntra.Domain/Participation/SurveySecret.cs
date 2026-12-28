using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Participation;

/// <summary>
/// Turns accounts into pseudonyms while a survey is open; its id is the survey's. Deleted at the end, and with it the
/// only way from an account to an answer.
/// </summary>
public class SurveySecret : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    /// <summary>Encrypted with a key that is not in the database.</summary>
    public string ProtectedKey { get; private set; } = default!;

    protected SurveySecret()
    {
    }

    public SurveySecret(Guid surveyId, Guid tenantId, string protectedKey) : base(surveyId)
    {
        TenantId = tenantId;
        ProtectedKey = protectedKey;
    }
}

/// <summary>Encrypts with a key kept outside the database, so that a copy of the database alone links nobody.</summary>
public interface ISecretProtector
{
    string Protect(byte[] secret);

    byte[] Unprotect(string protectedSecret);
}
