using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Orgyntra.Companies;

/// <summary>The company the request works in.</summary>
public interface ICompanyAppService : IApplicationService
{
    Task<CompanyDto> GetAsync();

    Task<CompanyDto> RenameAsync(CompanyRenameInput input);
}
