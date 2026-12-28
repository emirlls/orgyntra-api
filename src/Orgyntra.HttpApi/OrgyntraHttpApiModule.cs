using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace Orgyntra;

[DependsOn(typeof(OrgyntraApplicationContractsModule), typeof(AbpAspNetCoreMvcModule))]
public class OrgyntraHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
        => PreConfigure<IMvcBuilder>(mvc => mvc.AddApplicationPartIfNotExists(typeof(OrgyntraHttpApiModule).Assembly));

    /// <summary>Enums travel by name, so the contract does not depend on their numbers.</summary>
    public override void ConfigureServices(ServiceConfigurationContext context)
        => Configure<JsonOptions>(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
}
