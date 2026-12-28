using Volo.Abp.Application;
using Volo.Abp.Authorization;
using Volo.Abp.Modularity;

namespace Orgyntra;

[DependsOn(
    typeof(OrgyntraDomainSharedModule),
    typeof(AbpDddApplicationContractsModule),
    typeof(AbpAuthorizationModule)
)]
public class OrgyntraApplicationContractsModule : AbpModule
{
}
