using System;
using System.Threading.Tasks;
using Orgyntra.Common;
using Orgyntra.Constants;
using Orgyntra.Entities.EmailTickets;
using Orgyntra.Enums.Accounts;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Orgyntra.DomainServices.Accounts;

public class EmailTickets : DomainService
{
    private readonly IRepository<EmailTicket, Guid> _tickets;

    public EmailTickets(IRepository<EmailTicket, Guid> tickets)
    {
        _tickets = tickets;
    }

    /// <returns>The token to send, or nothing when one was sent a moment ago.</returns>
    public async Task<string?> IssueAsync(string email, EmailTicketPurpose purpose)
    {
        var normalized = EmailAddresses.Normalize(email);
        var ticket = await _tickets.FindAsync(x => x.Purpose == purpose && x.NormalizedEmail == normalized);
        if (ticket is null)
        {
            ticket = new EmailTicket(GuidGenerator.Create(), purpose, email);
            var first = ticket.IssueToken(Clock.Now);
            await _tickets.InsertAsync(ticket, autoSave: true);
            return first;
        }

        if (!ticket.MayIssueAgain(Clock.Now))
        {
            return null;
        }

        var token = ticket.IssueToken(Clock.Now);
        await _tickets.UpdateAsync(ticket, autoSave: true);
        return token;
    }

    public async Task<EmailTicket> GetAsync(string token, EmailTicketPurpose purpose)
    {
        var hash = SecretToken.Hash(token);
        var ticket = await _tickets.FindAsync(x => x.TokenHash == hash && x.Purpose == purpose);
        return ticket is not null && !ticket.IsExpired(Clock.Now)
            ? ticket
            : throw new BusinessException(ErrorCodes.EmailLinkInvalid);
    }

    /// <summary>Addresses of people who never came are not kept.</summary>
    public async Task DeleteExpiredAsync()
    {
        foreach (var purpose in Enum.GetValues<EmailTicketPurpose>())
        {
            var oldest = Clock.Now - EmailTicket.LifetimeOf(purpose);
            await _tickets.DeleteAsync(x => x.Purpose == purpose && x.IssuedAt <= oldest);
        }
    }

    /// <summary>When two requests bring the same link at once, the second fails here and is rolled back.</summary>
    public Task UseUpAsync(EmailTicket ticket) => _tickets.DeleteAsync(ticket, autoSave: true);
}
