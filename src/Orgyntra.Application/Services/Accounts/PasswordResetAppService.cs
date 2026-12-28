using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Orgyntra.DomainServices.Accounts;
using Orgyntra.Dtos.Accounts;
using Orgyntra.Enums.Accounts;
using Orgyntra.Mailing;
using Orgyntra.Security;
using Volo.Abp.Uow;

namespace Orgyntra.Services.Accounts;

[AllowAnonymous]
public class PasswordResetAppService : OrgyntraAppService, IPasswordResetAppService
{
    /// <summary>Sending takes time; every answer waits this long, so the time does not tell who has an account.</summary>
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(2);

    private readonly AccountDirectory _accounts;
    private readonly EmailTickets _tickets;
    private readonly Letters _letters;
    private readonly ISignInRevoker _signIns;

    public PasswordResetAppService(AccountDirectory accounts, EmailTickets tickets, Letters letters, ISignInRevoker signIns)
    {
        _accounts = accounts;
        _tickets = tickets;
        _letters = letters;
        _signIns = signIns;
    }

    public async Task RequestAsync(EmailInput input)
    {
        var answerTime = Task.Delay(AnswerTime);
        try
        {
            // On its own, so that nothing that fails here reaches the answer.
            using var unitOfWork = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            if (await _accounts.FindAsync(input.Email) is { } account
                && await _tickets.IssueAsync(account.Email, EmailTicketPurpose.ResetPassword) is { } token)
            {
                await _letters.SendPasswordResetAsync(account.Email, token);
            }

            await unitOfWork.CompleteAsync();
        }
        catch (Exception exception)
        {
            // An error would say that the account exists. Its message can hold the address, so only its kind is logged.
            Logger.LogError("A password reset mail was not sent: {Error}", exception.GetType().Name);
        }

        await answerTime;
    }

    public async Task ResetAsync(PasswordResetInput input)
    {
        var ticket = await _tickets.GetAsync(input.Token, EmailTicketPurpose.ResetPassword);
        var account = await _accounts.ResetPasswordAsync(ticket.Email, input.Password);
        await _tickets.UseUpAsync(ticket);
        await _signIns.RevokeAsync(account.Id);
    }
}
