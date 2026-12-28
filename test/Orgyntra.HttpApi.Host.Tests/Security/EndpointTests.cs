using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Infrastructure;
using Shouldly;
using Xunit;

namespace Orgyntra.Security;

/// <summary>A new address is closed until it is added here on purpose.</summary>
public class EndpointTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public void Only_these_addresses_are_open_to_strangers()
    {
        var open = api.Services.GetRequiredService<IEnumerable<EndpointDataSource>>().SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null || e.Metadata.GetMetadata<IAuthorizeData>() is null)
            .Select(e => $"{string.Join(',', e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])} {e.RoutePattern.RawText}")
            // The conventional routes lead to no controller of this application; the last one exists in development only.
            .Where(e => !e.Contains("{controller=Home}") && !e.EndsWith("/SetCsrfCookie", StringComparison.Ordinal))
            .Distinct().Order(StringComparer.Ordinal);

        open.ShouldBe(
        [
            " /health",
            "GET api/app/sign-up",
            "GET connect/endsession",
            "GET,POST connect/authorize",
            "GET,POST connect/token",
            "POST api/app/invitation-acceptance/preview",
            "POST api/app/invitation-acceptance/sign-up",
            "POST api/app/password-reset",
            "POST api/app/password-reset/request",
            "POST api/app/sign-up",
            "POST api/app/sign-up/preview",
            "POST api/app/sign-up/request"
        ]);
    }
}
