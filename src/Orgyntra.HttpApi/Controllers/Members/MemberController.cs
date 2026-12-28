using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orgyntra.Dtos.Members;
using Orgyntra.Services.Members;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Controllers.Members;

[Authorize]
[Route(Api + "/members")]
public class MemberController(IMemberAppService members) : OrgyntraController, IMemberAppService
{
    [HttpGet]
    public Task<PagedResultDto<MemberDto>> GetListAsync([FromQuery] MemberListInput input) => members.GetListAsync(input);

    [HttpPut("{id:guid}")]
    public Task UpdateAsync(Guid id, MemberUpdateInput input) => members.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task RemoveAsync(Guid id) => members.RemoveAsync(id);
}
