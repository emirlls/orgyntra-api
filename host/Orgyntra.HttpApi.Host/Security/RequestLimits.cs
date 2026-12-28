using System;
using System.Linq;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Orgyntra.Security;

/// <summary>
/// Slows down password guessing, mass sign-up and mail flooding. Counted per address in memory only. The limits are
/// generous because a whole office can share one address; ABP also locks an account after repeated wrong passwords.
/// </summary>
public static class RequestLimits
{
    private sealed record Rule(string Name, string Path, int Permits, TimeSpan Window);

    public static void AddRequestLimits(this IServiceCollection services, IConfiguration configuration)
    {
        int Limit(string name, int usual) => configuration.GetValue($"RequestLimits:{name}", usual);

        // The first that matches counts.
        Rule[] rules =
        [
            new("sign-in", "/connect/token", Limit("SignInsPerMinute", 60), TimeSpan.FromMinutes(1)),
            new("sign-up", "/api/app/sign-up", Limit("SignUpsPerHour", 30), TimeSpan.FromHours(1)),
            new("password-reset", "/api/app/password-reset", Limit("PasswordResetsPerHour", 30), TimeSpan.FromHours(1)),
            new("acceptance", "/api/app/invitation-acceptance", Limit("AcceptancesPerMinute", 120), TimeSpan.FromMinutes(1)),
            new("invitation", "/api/app/invitations", Limit("InvitationsPerHour", 500), TimeSpan.FromHours(1))
        ];

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var rule = HttpMethods.IsPost(context.Request.Method)
                    ? rules.FirstOrDefault(r => context.Request.Path.StartsWithSegments(r.Path))
                    : null;
                return rule is null
                    ? RateLimitPartition.GetNoLimiter("other")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        $"{rule.Name}:{context.Connection.RemoteIpAddress}",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = rule.Permits, Window = rule.Window });
            });
        });
    }
}
