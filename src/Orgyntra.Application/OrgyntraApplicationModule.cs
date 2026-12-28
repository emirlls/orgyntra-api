using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Accounts;
using Orgyntra.Mailing;
using Orgyntra.Permissions;
using Volo.Abp.Application;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace Orgyntra;

[DependsOn(
    typeof(OrgyntraDomainModule),
    typeof(OrgyntraApplicationContractsModule),
    typeof(AbpDddApplicationModule)
)]
public class OrgyntraApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<SignUpOptions>(context.Services.GetConfiguration().GetSection(SignUpOptions.Section));

        Configure<ClientOptions>(context.Services.GetConfiguration().GetSection(ClientOptions.Section));

        // Roles decide everything; ABP's stored user, role and client grants are not used.
        Configure<AbpPermissionOptions>(options =>
        {
            options.ValueProviders.Clear();
            options.ValueProviders.Add<CompanyRolePermissionValueProvider>();
        });
    }
}
