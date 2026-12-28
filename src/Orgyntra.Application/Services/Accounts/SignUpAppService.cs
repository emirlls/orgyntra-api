using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Accounts;
using Orgyntra.DomainServices.Companies;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Enums.Accounts;
using Orgyntra.Mailing;
using Orgyntra.Options;
using Volo.Abp;

namespace Orgyntra.Services.Accounts;

[AllowAnonymous]
public class SignUpAppService : OrgyntraAppService, ISignUpAppService
{
    private readonly AccountDirectory _accounts;
    private readonly CompanyOpener _companies;
    private readonly EmailTickets _tickets;
    private readonly Letters _letters;
    private readonly SignUpOptions _options;

    public SignUpAppService(
        AccountDirectory accounts, CompanyOpener companies, EmailTickets tickets, Letters letters, IOptions<SignUpOptions> options)
    {
        _accounts = accounts;
        _companies = companies;
        _tickets = tickets;
        _letters = letters;
        _options = options.Value;
    }

    public Task<SignUpStatusDto> GetStatusAsync() => Task.FromResult(new SignUpStatusDto { IsOpen = _options.IsOpen });

    public async Task RequestAsync(EmailInput input)
    {
        EnsureOpen();
        if (await _tickets.IssueAsync(input.Email, EmailTicketPurpose.OpenCompany) is not { } token)
        {
            return;
        }

        // Only the owner of the mailbox learns that there is an account already.
        if (await _accounts.FindAsync(input.Email) is { } account)
        {
            await _letters.SendAccountExistsAsync(account.Email);
        }
        else
        {
            await _letters.SendOpenCompanyAsync(input.Email.Trim(), token);
        }
    }

    public async Task<EmailLinkDto> PreviewAsync(EmailTokenInput input)
        => new() { Email = (await _tickets.GetAsync(input.Token, EmailTicketPurpose.OpenCompany)).Email };

    /// <summary>One transaction: without the company there is no account either, and the other way round.</summary>
    public async Task<SignUpResultDto> SignUpAsync(SignUpInput input)
    {
        EnsureOpen();
        var ticket = await _tickets.GetAsync(input.Token, EmailTicketPurpose.OpenCompany);
        var account = await _accounts.CreateAsync(new NewAccount(ticket.Email, input.Password, input.Name, input.Surname));
        var company = await _companies.OpenAsync(input.CompanyName, account.Id);
        await _tickets.UseUpAsync(ticket);
        return new SignUpResultDto { CompanyId = company.Id, Email = account.Email };
    }

    private void EnsureOpen()
    {
        if (!_options.IsOpen)
        {
            throw new BusinessException(ErrorCodes.SignUpClosed);
        }
    }
}
