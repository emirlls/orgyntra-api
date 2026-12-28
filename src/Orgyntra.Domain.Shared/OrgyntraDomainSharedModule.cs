using Orgyntra.Constants;
using Orgyntra.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Volo.Abp.Validation.Localization;
using Volo.Abp.VirtualFileSystem;

namespace Orgyntra;

[DependsOn(typeof(AbpValidationModule))]
public class OrgyntraDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options => options.FileSets.AddEmbedded<OrgyntraDomainSharedModule>());

        Configure<AbpLocalizationOptions>(options =>
        {
            options.DefaultResourceType = typeof(OrgyntraResource);
            options.Resources
                .Add<OrgyntraResource>("tr")
                .AddBaseTypes(typeof(AbpValidationResource))
                .AddVirtualJson("/Localization/Texts");
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
            options.MapCodeNamespace(ErrorCodes.Namespace, typeof(OrgyntraResource)));
    }
}
