using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Companies;
using Orgyntra.Services.Departments;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Departments;

[Authorize]
[Route(Api + "/departments")]
public class DepartmentController(IDepartmentAppService departments) : OrgyntraController, IDepartmentAppService
{
    [HttpGet]
    public Task<ListResultDto<CompanyUnitDto>> GetListAsync() => departments.GetListAsync();

    [HttpPost]
    public Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input) => departments.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task RenameAsync(Guid id, CompanyUnitInput input) => departments.RenameAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task DeleteAsync(Guid id) => departments.DeleteAsync(id);
}
