namespace Orgyntra.DomainServices.Participation;

/// <summary>Encrypts with a key kept outside the database, so that a copy of the database alone links nobody.</summary>
public interface ISecretProtector
{
    string Protect(byte[] secret);

    byte[] Unprotect(string protectedSecret);
}
