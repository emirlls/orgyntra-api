using System;
using System.Linq;
using System.Security.Claims;
using Volo.Abp.Security.Claims;

namespace Orgyntra.Permissions;

public static class PlatformAdmin
{
    /// <summary>The role ABP seeds for the first platform account.</summary>
    public const string RoleName = "admin";

    public static bool Is(ClaimsPrincipal principal)
        => principal.FindAll(AbpClaimTypes.Role).Any(c => string.Equals(c.Value, RoleName, StringComparison.Ordinal));
}
