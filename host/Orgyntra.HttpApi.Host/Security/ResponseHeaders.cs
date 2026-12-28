using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Net.Http.Headers;

namespace Orgyntra.Security;

/// <summary>
/// Answers hold personal data, such as what somebody has written in a survey, so no browser or proxy keeps them; and
/// none of them is a page.
/// </summary>
public static class ResponseHeaders
{
    public static void UseResponseHeaders(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        // The test page of the development environment needs its scripts.
        if (!context.Request.Path.StartsWithSegments("/swagger"))
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers[HeaderNames.CacheControl] = "no-store";
                headers[HeaderNames.XContentTypeOptions] = "nosniff";
                headers[HeaderNames.ContentSecurityPolicy] = "default-src 'none'; frame-ancestors 'none'";
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
        }

        return next(context);
    });
}
