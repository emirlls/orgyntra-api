using Orgyntra.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Orgyntra.Controllers;

public abstract class OrgyntraController : AbpControllerBase
{
    public const string Api = "api/app";

    protected OrgyntraController()
    {
        LocalizationResource = typeof(OrgyntraResource);
    }
}
