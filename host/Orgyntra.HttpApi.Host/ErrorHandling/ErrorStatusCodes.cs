using System;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Orgyntra.ErrorHandling;

/// <summary>
/// A refused password or address is the caller's input error (400); ABP answers it as forbidden (403). A name or
/// address that another request took in the same moment is a conflict (409), not a server error.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IHttpExceptionStatusCodeFinder))]
public class ErrorStatusCodes : DefaultHttpExceptionStatusCodeFinder, ITransientDependency
{
    public ErrorStatusCodes(IOptions<AbpExceptionHttpStatusCodeOptions> options) : base(options)
    {
    }

    public override HttpStatusCode GetStatusCode(HttpContext httpContext, Exception exception) => exception switch
    {
        AbpIdentityResultException => HttpStatusCode.BadRequest,
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => HttpStatusCode.Conflict,
        _ => base.GetStatusCode(httpContext, exception)
    };
}
