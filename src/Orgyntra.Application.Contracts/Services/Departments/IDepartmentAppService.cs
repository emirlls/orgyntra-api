using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Companies;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Departments;

public interface IDepartmentAppService : IApplicationService
{
    Task<ListResultDto<CompanyUnitDto>> GetListAsync();

    Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input);

    Task RenameAsync(Guid id, CompanyUnitInput input);

    /// <summary>Its members stay in the company, without a department.</summary>
    Task DeleteAsync(Guid id);
}
