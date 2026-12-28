using System;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Orgyntra.Security;

/// <summary>
/// Slows down password guessing and mass sign-up. Counted per address in memory only. The sign-in limit is generous
/// because a whole office can share one address; ABP also locks an account after repeated wrong passwords.
/// </summary>
public static class RequestLimits
{
    public static void AddRequestLimits(this IServiceCollection services, IConfiguration configuration)
    {
        var signIns = configuration.GetValue("RequestLimits:SignInsPerMinute", 60);
        var signUps = configuration.GetValue("RequestLimits:SignUpsPerHour", 10);
        var invitations = configuration.GetValue("RequestLimits:InvitationsPerMinute", 120);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var address = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                if (HttpMethods.IsPost(context.Request.Method) && context.Request.Path.StartsWithSegments("/connect/token"))
                {
                    return Window($"sign-in:{address}", signIns, TimeSpan.FromMinutes(1));
                }

                if (HttpMethods.IsPost(context.Request.Method) && context.Request.Path.StartsWithSegments("/api/app/sign-up"))
                {
                    return Window($"sign-up:{address}", signUps, TimeSpan.FromHours(1));
                }

                // Reached only with an invitation, but hashing a password is costly; a whole office may join in one minute.
                if (HttpMethods.IsPost(context.Request.Method) && context.Request.Path.StartsWithSegments("/api/app/invitation-acceptance"))
                {
                    return Window($"invitation:{address}", invitations, TimeSpan.FromMinutes(1));
                }

                return RateLimitPartition.GetNoLimiter("other");
            });
        });
    }

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });
}
