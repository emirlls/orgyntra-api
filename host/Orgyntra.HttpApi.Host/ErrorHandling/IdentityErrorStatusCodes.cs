using System;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Orgyntra.ErrorHandling;

/// <summary>A refused password or address is the caller's input error (400); ABP answers it as forbidden (403).</summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IHttpExceptionStatusCodeFinder))]
public class IdentityErrorStatusCodes : DefaultHttpExceptionStatusCodeFinder, ITransientDependency
{
    public IdentityErrorStatusCodes(IOptions<AbpExceptionHttpStatusCodeOptions> options) : base(options)
    {
    }

    public override HttpStatusCode GetStatusCode(HttpContext httpContext, Exception exception)
        => exception is AbpIdentityResultException ? HttpStatusCode.BadRequest : base.GetStatusCode(httpContext, exception);
}
