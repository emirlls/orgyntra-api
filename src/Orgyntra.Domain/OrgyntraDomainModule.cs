using Volo.Abp.Domain;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.TenantManagement;

namespace Orgyntra;

[DependsOn(
    typeof(OrgyntraDomainSharedModule),
    typeof(AbpDddDomainModule),
    typeof(AbpIdentityDomainModule),
    typeof(AbpTenantManagementDomainModule)
)]
public class OrgyntraDomainModule : AbpModule
{
}
