using Orgyntra.Localization;
using Volo.Abp.Application.Services;

namespace Orgyntra;

public abstract class OrgyntraAppService : ApplicationService
{
    protected OrgyntraAppService()
    {
        LocalizationResource = typeof(OrgyntraResource);
    }
}
