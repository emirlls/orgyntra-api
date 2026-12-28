using System.Threading.Tasks;
using Orgyntra.Dtos.Companies;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Companies;

/// <summary>The company the request works in.</summary>
public interface ICompanyAppService : IApplicationService
{
    Task<CompanyDto> GetAsync();

    Task<CompanyDto> RenameAsync(CompanyRenameInput input);
}
