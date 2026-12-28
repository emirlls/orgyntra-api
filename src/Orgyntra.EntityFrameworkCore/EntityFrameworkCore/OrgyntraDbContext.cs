using Microsoft.EntityFrameworkCore;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.Entities.AuditEntries;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Entities.CompanyInvitations;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.CompanySuspensions;
using Orgyntra.Entities.Departments;
using Orgyntra.Entities.EmailTickets;
using Orgyntra.Entities.InsightThemes;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.SurveyInvitations;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.SurveySecrets;
using Orgyntra.Entities.Surveys;
using Orgyntra.Entities.Teams;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Authorizations;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.OpenIddict.Tokens;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace Orgyntra.EntityFrameworkCore;

/// <summary>
/// Every table of the application, ABP's identity, sign-in and tenant tables included, so opening a company with its
/// first account is one transaction and there is one line of migrations.
/// </summary>
[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(IOpenIddictDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName(ConnectionName)]
public class OrgyntraDbContext : AbpDbContext<OrgyntraDbContext>, IIdentityDbContext, IOpenIddictDbContext, ITenantManagementDbContext
{
    public const string ConnectionName = "Default";
    public const string MigrationsTable = "__migrations";

    public DbSet<CompanyMember> CompanyMembers { get; set; } = default!;
    public DbSet<Department> Departments { get; set; } = default!;
    public DbSet<Team> Teams { get; set; } = default!;
    public DbSet<TeamMember> TeamMembers { get; set; } = default!;
    public DbSet<CompanyInvitation> CompanyInvitations { get; set; } = default!;
    public DbSet<EmailTicket> EmailTickets { get; set; } = default!;
    public DbSet<Survey> Surveys { get; set; } = default!;
    public DbSet<SurveyInvitation> SurveyInvitations { get; set; } = default!;
    public DbSet<SurveySecret> SurveySecrets { get; set; } = default!;
    public DbSet<PendingResponse> PendingResponses { get; set; } = default!;
    public DbSet<SurveyResultGroup> SurveyResultGroups { get; set; } = default!;
    public DbSet<SurveyTally> SurveyTallies { get; set; } = default!;
    public DbSet<SurveyComment> SurveyComments { get; set; } = default!;
    public DbSet<AnalysisRun> AnalysisRuns { get; set; } = default!;
    public DbSet<CommentTopic> CommentTopics { get; set; } = default!;
    public DbSet<InsightTheme> InsightThemes { get; set; } = default!;
    public DbSet<AuditEntry> AuditEntries { get; set; } = default!;
    public DbSet<CompanySuspension> CompanySuspensions { get; set; } = default!;

    public DbSet<IdentityUser> Users { get; set; } = default!;
    public DbSet<IdentityRole> Roles { get; set; } = default!;
    public DbSet<IdentityClaimType> ClaimTypes { get; set; } = default!;
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; } = default!;
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; } = default!;
    public DbSet<IdentityLinkUser> LinkUsers { get; set; } = default!;
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; } = default!;
    public DbSet<IdentitySession> Sessions { get; set; } = default!;

    public DbSet<OpenIddictApplication> Applications { get; set; } = default!;
    public DbSet<OpenIddictAuthorization> Authorizations { get; set; } = default!;
    public DbSet<OpenIddictScope> Scopes { get; set; } = default!;
    public DbSet<OpenIddictToken> Tokens { get; set; } = default!;

    public DbSet<Tenant> Tenants { get; set; } = default!;
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; } = default!;

    /// <summary>ABP reads these prefixes while it builds the model, so they are set before the first model exists.</summary>
    static OrgyntraDbContext()
    {
        AbpCommonDbProperties.DbTablePrefix = string.Empty;
        AbpIdentityDbProperties.DbTablePrefix = string.Empty;
        AbpTenantManagementDbProperties.DbTablePrefix = string.Empty;
        AbpOpenIddictDbProperties.DbTablePrefix = "Oidc";
    }

    public OrgyntraDbContext(DbContextOptions<OrgyntraDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ApplyConfigurationsFromAssembly(typeof(OrgyntraDbContext).Assembly);

        builder.UseSnakeCaseNames();
    }
}
