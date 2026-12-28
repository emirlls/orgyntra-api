using System;
using Microsoft.AspNetCore.DataProtection;
using Orgyntra.DomainServices.Participation;
using Volo.Abp.DependencyInjection;

namespace Orgyntra.Security;

/// <summary>Uses the data protection keys, which are files on the server and not part of the database or its backups.</summary>
public class SecretProtector : ISecretProtector, ISingletonDependency
{
    private readonly IDataProtector _protector;

    public SecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("Orgyntra.SurveySecret");
    }

    public string Protect(byte[] secret) => Convert.ToBase64String(_protector.Protect(secret));

    public byte[] Unprotect(string protectedSecret) => _protector.Unprotect(Convert.FromBase64String(protectedSecret));
}
