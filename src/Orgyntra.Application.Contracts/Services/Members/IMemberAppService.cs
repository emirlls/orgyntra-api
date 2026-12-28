using System;
using System.Threading.Tasks;
using Orgyntra.Dtos.Members;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Orgyntra.Services.Members;

public interface IMemberAppService : IApplicationService
{
    Task<PagedResultDto<MemberDto>> GetListAsync(MemberListInput input);

    Task UpdateAsync(Guid id, MemberUpdateInput input);

    Task RemoveAsync(Guid id);
}
