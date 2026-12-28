using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Orgyntra.Companies;
using Volo.Abp;

namespace Orgyntra.Accounts;

[AllowAnonymous]
public class SignUpAppService : OrgyntraAppService, ISignUpAppService
{
    private readonly AccountDirectory _accounts;
    private readonly CompanyOpener _companies;
    private readonly SignUpOptions _options;

    public SignUpAppService(AccountDirectory accounts, CompanyOpener companies, IOptions<SignUpOptions> options)
    {
        _accounts = accounts;
        _companies = companies;
        _options = options.Value;
    }

    public Task<SignUpStatusDto> GetStatusAsync() => Task.FromResult(new SignUpStatusDto { IsOpen = _options.IsOpen });

    /// <summary>One transaction: without the company there is no account either, and the other way round.</summary>
    public async Task<SignUpResultDto> SignUpAsync(SignUpInput input)
    {
        if (!_options.IsOpen)
        {
            throw new BusinessException(ErrorCodes.SignUpClosed);
        }

        var account = await _accounts.CreateAsync(new NewAccount(input.Email, input.Password, input.Name, input.Surname));
        var company = await _companies.OpenAsync(input.CompanyName, account.Id);
        return new SignUpResultDto { CompanyId = company.Id };
    }
}
