using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Orgyntra.Accounts;

public enum EmailTicketPurpose
{
    OpenCompany = 1,
    ResetPassword = 2
}

/// <summary>
/// Proves that someone reads the mail of an address: its link is sent there and nowhere else. Accounts are created
/// only through such a link, so there is never an account with an unproven address. Deleted when used.
/// </summary>
public class EmailTicket : AggregateRoot<Guid>
{
    /// <summary>A second request within this time sends nothing, so nobody's mailbox can be flooded.</summary>
    public static readonly TimeSpan Pause = TimeSpan.FromMinutes(1);

    public EmailTicketPurpose Purpose { get; private set; }

    public string Email { get; private set; } = default!;

    public string NormalizedEmail { get; private set; } = default!;

    public string TokenHash { get; private set; } = default!;

    public DateTime IssuedAt { get; private set; }

    protected EmailTicket()
    {
    }

    public EmailTicket(Guid id, EmailTicketPurpose purpose, string email) : base(id)
    {
        Purpose = purpose;
        Email = Check.NotNullOrWhiteSpace(email, nameof(email)).Trim();
        NormalizedEmail = EmailAddresses.Normalize(email);
    }

    /// <summary>Makes a new link; the one before it stops working.</summary>
    public string IssueToken(DateTime now)
    {
        var token = SecretToken.Create();
        TokenHash = SecretToken.Hash(token);
        IssuedAt = now;
        return token;
    }

    public bool MayIssueAgain(DateTime now) => now >= IssuedAt + Pause;

    public bool IsExpired(DateTime now) => now >= IssuedAt + LifetimeOf(Purpose);

    public static TimeSpan LifetimeOf(EmailTicketPurpose purpose)
        => purpose == EmailTicketPurpose.ResetPassword ? TimeSpan.FromHours(1) : TimeSpan.FromHours(24);
}
