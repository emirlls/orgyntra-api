using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Audit;
using Orgyntra.Dtos.Companies;
using Orgyntra.Entities.CompanyUnits;
using Orgyntra.Entities.Departments;
using Orgyntra.Enums.Audit;
using Orgyntra.Permissions;
using Orgyntra.Repositories.CompanyMembers;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Orgyntra.Services.Departments;

[Authorize(OrgyntraPermissions.Company.ViewPeople)]
public class DepartmentAppService : OrgyntraAppService, IDepartmentAppService
{
    private readonly IRepository<Department, Guid> _departments;
    private readonly ICompanyMemberRepository _members;
    private readonly AuditTrail _audit;

    public DepartmentAppService(IRepository<Department, Guid> departments, ICompanyMemberRepository members, AuditTrail audit)
    {
        _departments = departments;
        _members = members;
        _audit = audit;
    }

    public async Task<ListResultDto<CompanyUnitDto>> GetListAsync()
    {
        var members = await _members.GetQueryableAsync();
        var departments = await _departments.GetQueryableAsync();
        return new ListResultDto<CompanyUnitDto>(await AsyncExecuter.ToListAsync(departments
            .OrderBy(d => d.Name)
            .Select(d => new CompanyUnitDto { Id = d.Id, Name = d.Name, MemberCount = members.Count(m => m.DepartmentId == d.Id && m.IsActive) })));
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task<CompanyUnitDto> CreateAsync(CompanyUnitInput input)
    {
        await EnsureNameIsFreeAsync(input.Name, null);
        var department = await _departments.InsertAsync(new Department(GuidGenerator.Create(), CurrentTenant.GetId(), input.Name));
        await _audit.RecordAsync(AuditAction.DepartmentCreated, department.Name);
        return new CompanyUnitDto { Id = department.Id, Name = department.Name };
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task RenameAsync(Guid id, CompanyUnitInput input)
    {
        var department = await _departments.GetAsync(id);
        await EnsureNameIsFreeAsync(input.Name, id);
        department.Rename(input.Name);
        await _departments.UpdateAsync(department);
        await _audit.RecordAsync(AuditAction.DepartmentRenamed, department.Name);
    }

    [Authorize(OrgyntraPermissions.Company.ManagePeople)]
    public async Task DeleteAsync(Guid id)
    {
        var department = await _departments.GetAsync(id);
        await _departments.DeleteAsync(department);
        await _audit.RecordAsync(AuditAction.DepartmentDeleted, department.Name);
    }

    private async Task EnsureNameIsFreeAsync(string name, Guid? ownId)
    {
        var normalized = CompanyUnit.Normalize(name);
        if (await _departments.AnyAsync(x => x.NormalizedName == normalized && x.Id != ownId))
        {
            throw new BusinessException(ErrorCodes.UnitNameTaken);
        }
    }
}
