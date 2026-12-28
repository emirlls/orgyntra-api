using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using Orgyntra.BackgroundWork;
using Orgyntra.Constants;
using Orgyntra.DomainServices.Insights;
using Orgyntra.EntityFrameworkCore;
using Orgyntra.HealthChecks;
using Orgyntra.Insights;
using Orgyntra.Mailing;
using Orgyntra.MultiTenancy;
using Orgyntra.Security;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.ApiExploring;
using Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations;
using Volo.Abp.AspNetCore.Mvc.Localization;
using Volo.Abp.AspNetCore.Mvc.ProxyScripting;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Identity.AspNetCore;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict;
using Volo.Abp.SecurityLog;
using Volo.Abp.Swashbuckle;
using Volo.Abp.Timing;

namespace Orgyntra;

[DependsOn(
    typeof(OrgyntraApplicationModule),
    typeof(OrgyntraEntityFrameworkCoreModule),
    typeof(OrgyntraHttpApiModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpIdentityAspNetCoreModule),
    typeof(AbpOpenIddictAspNetCoreModule)
)]
public class OrgyntraHttpApiHostModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        PreConfigure<OpenIddictBuilder>(builder => builder.AddValidation(options =>
        {
            options.AddAudiences(AuthNames.Audience);
            options.UseLocalServer();
            options.UseAspNetCore();
        }));

        PreConfigure<OpenIddictServerBuilder>(builder =>
        {
            builder.SetAccessTokenLifetime(TimeSpan.FromHours(1));
            builder.SetRefreshTokenLifetime(TimeSpan.FromDays(14));
            // Behind the reverse proxy the request does not show the public address.
            builder.SetIssuer(new Uri(configuration["App:SelfUrl"]!));
        });

        if (!configuration.GetValue<bool>("Auth:UseDevelopmentCertificate"))
        {
            var path = configuration["Auth:CertificatePath"]!;
            var passphrase = configuration["Auth:CertificatePassphrase"]!;
            TokenCertificate.CreateIfMissing(path, passphrase);
            PreConfigure<AbpOpenIddictAspNetCoreOptions>(options => options.AddDevelopmentEncryptionAndSigningCertificate = false);
            PreConfigure<OpenIddictServerBuilder>(builder => builder.AddProductionEncryptionAndSigningCertificate(path, passphrase));
        }
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;
        var configuration = services.GetConfiguration();

        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
        Configure<AbpTenantResolveOptions>(options =>
        {
            options.TenantResolvers.Clear();
            options.TenantResolvers.Add(new MemberCompanyResolver());
        });

        // ABP's own auditing writes the user, address and parameters of each request, answers included. Administrative
        // actions are written down by AuditTrail instead.
        Configure<AbpAuditingOptions>(options => options.IsEnabled = false);
        // Otherwise the address, browser and time of each sign-in stay in the database.
        Configure<AbpSecurityLogOptions>(options => options.IsEnabled = false);

        // Open to everyone, and nothing here uses them: they describe the whole API, its permissions and settings.
        Configure<AbpAspNetCoreMvcOptions>(options => options.ControllersToRemove.UnionWith(
        [
            typeof(AbpApiDefinitionController), typeof(AbpServiceProxyScriptController),
            typeof(AbpApplicationConfigurationController), typeof(AbpApplicationConfigurationScriptController),
            typeof(AbpApplicationLocalizationController), typeof(AbpApplicationLocalizationScriptController),
            typeof(AbpLanguagesController)
        ]));

        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            options.Map(ErrorCodes.CompanyNameTaken, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.CompanyHasMembers, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.EmailTaken, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.UnitNameTaken, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.LastAdmin, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.AlreadyMember, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.AlreadyInvited, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.InvitationInvalid, HttpStatusCode.Gone);
            options.Map(ErrorCodes.EmailLinkInvalid, HttpStatusCode.Gone);
            options.Map(ErrorCodes.MailNotSent, HttpStatusCode.ServiceUnavailable);
            options.Map(ErrorCodes.SurveyWrongStatus, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.SurveyWithoutQuestions, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.SurveyWithoutInvitees, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.SurveyEndNotInFuture, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.QuestionOptionsInvalid, HttpStatusCode.BadRequest);
            options.Map(ErrorCodes.SurveyLinkInvalid, HttpStatusCode.NotFound);
            options.Map(ErrorCodes.AnswersInvalid, HttpStatusCode.BadRequest);
            options.Map(ErrorCodes.SurveyNotOpen, HttpStatusCode.Conflict);
            options.Map(ErrorCodes.AnalysisWrongStatus, HttpStatusCode.Conflict);
        });

        ConfigureSignIn(services, configuration);
        ConfigureProxyHeaders(configuration);
        ConfigureSwagger(services);
        ConfigureMail(services, configuration);
        ConfigureInsights(services, configuration);
        services.AddRequestLimits(configuration);
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        // Exact origins, and no credentials: the client sends a bearer header, never a cookie.
        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins((configuration["App:CorsOrigins"] ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(origin => origin.TrimEnd('/')).ToArray())
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithAbpExposedHeaders()));

        var keys = services.AddDataProtection().SetApplicationName("Orgyntra");
        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            keys.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }
        else if (!services.GetAbpHostEnvironment().IsDevelopment())
        {
            // They open the survey secrets; with keys that vanish on a restart nobody could update an answer.
            throw new InvalidOperationException("DataProtection:KeysPath must be set.");
        }
    }

    private static void ConfigureSignIn(IServiceCollection services, IConfiguration configuration)
    {
        services.ForwardIdentityAuthenticationForBearer(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

        // There is no login page here: without the cookie scheme's redirects a caller gets a plain 401 or 403.
        services.ConfigureApplicationCookie(options =>
        {
            options.Events.OnRedirectToLogin = redirect => Answer(redirect.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = redirect => Answer(redirect.Response, StatusCodes.Status403Forbidden);
        });

        if (!configuration.GetValue<bool>("Auth:RequireHttps"))
        {
            services.Configure<OpenIddictServerAspNetCoreOptions>(options => options.DisableTransportSecurityRequirement = true);
        }

        static Task Answer(HttpResponse response, int statusCode)
        {
            response.StatusCode = statusCode;
            return Task.CompletedTask;
        }
    }

    private void ConfigureMail(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(MailOptions.Section);
        var options = section.Get<MailOptions>() ?? new MailOptions();
        // Without e-mail nobody could open an account, so it is better not to start.
        if (string.IsNullOrWhiteSpace(options.FromAddress)
            || (string.IsNullOrWhiteSpace(options.Host) && string.IsNullOrWhiteSpace(options.PickupDirectory)))
        {
            throw new InvalidOperationException("Mail:FromAddress and Mail:Host (or, for development, Mail:PickupDirectory) must be set.");
        }

        Configure<MailOptions>(section);
    }

    /// <summary>Without an address nothing is analysed: written answers wait, and everything else works.</summary>
    private void ConfigureInsights(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(InsightOptions.Section);
        var options = section.Get<InsightOptions>() ?? new InsightOptions();
        if (options.ServiceUrl is { Length: > 0 } && string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("Insights:ApiKey must be set together with Insights:ServiceUrl.");
        }

        Configure<InsightOptions>(section);
        services.AddHttpClient<IInsightModel, HttpInsightModel>(client =>
        {
            client.BaseAddress = new Uri(options.ServiceUrl is { Length: > 0 } url ? url : "http://localhost");
            client.DefaultRequestHeaders.Add("X-Api-Key", options.ApiKey);
            // Two attempts at a theme on a server without a graphics card.
            client.Timeout = TimeSpan.FromMinutes(15);
        });
    }

    /// <summary>Only when nginx is in front, which overwrites these headers; otherwise a caller could make them up.</summary>
    private void ConfigureProxyHeaders(IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("App:BehindReverseProxy"))
        {
            Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            });
        }
    }

    private static void ConfigureSwagger(IServiceCollection services)
        => services.AddAbpSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Orgyntra API", Version = "v1" });
            options.DocInclusionPredicate((_, description) => description.RelativePath?.StartsWith("api/app/") == true);
            options.CustomSchemaIds(type => type.FullName);
        });

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        OnApplicationInitialization(context);
        await context.AddBackgroundWorkerAsync<SurveyCloser>();
        await context.AddBackgroundWorkerAsync<EmailTicketCleaner>();
        await context.AddBackgroundWorkerAsync<DeletedAnswerCleaner>();
        await context.AddBackgroundWorkerAsync<NightlyAnalyzer>();
        await context.AddBackgroundWorkerAsync<OldCommentCleaner>();
        await context.AddBackgroundWorkerAsync<OldAuditEntryCleaner>();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var isDevelopment = context.GetEnvironment().IsDevelopment();

        if (context.GetConfiguration().GetValue<bool>("App:BehindReverseProxy"))
        {
            app.UseForwardedHeaders();
        }

        // After the forwarded headers, so the limits count the visitor's address and not the proxy's.
        app.UseRateLimiter();
        app.UseResponseHeaders();
        app.UseAbpRequestLocalization();
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication();
        app.UseAbpOpenIddictValidation();
        app.UseMultiTenancy();
        app.UseMiddleware<CompanyClaimMiddleware>();
        app.UseUnitOfWork();
        app.UseAuthorization();

        if (isDevelopment)
        {
            app.UseSwagger();
            app.UseAbpSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Orgyntra API"));
        }

        app.UseConfiguredEndpoints(endpoints => endpoints.MapHealthChecks("/health"));
    }
}
