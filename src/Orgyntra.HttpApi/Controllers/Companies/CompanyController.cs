using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Companies;
using Orgyntra.Services.Companies;

namespace Orgyntra.Controllers.Companies;

/// <summary>The company named in the <c>__tenant</c> header.</summary>
[Authorize]
[Route(Api + "/company")]
public class CompanyController : OrgyntraController, ICompanyAppService
{
    private readonly ICompanyAppService _company;

    public CompanyController(ICompanyAppService company)
    {
        _company = company;
    }

    [HttpGet]
    public Task<CompanyDto> GetAsync() => _company.GetAsync();

    [HttpPut]
    public Task<CompanyDto> RenameAsync(CompanyRenameInput input) => _company.RenameAsync(input);
}
