using System;
using Microsoft.Extensions.DependencyInjection;
using Orgyntra.Entities.AnalysisRuns;
using Orgyntra.Entities.AuditEntries;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Entities.CompanyMembers;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.SurveyInvitations;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.SurveySecrets;
using Orgyntra.Entities.Surveys;
using Orgyntra.Entities.Teams;
using Orgyntra.Repositories.AnalysisRuns;
using Orgyntra.Repositories.AuditEntries;
using Orgyntra.Repositories.CompanyMembers;
using Orgyntra.Repositories.PendingResponses;
using Orgyntra.Repositories.SurveyComments;
using Orgyntra.Repositories.Surveys;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace Orgyntra.EntityFrameworkCore;

[DependsOn(
    typeof(OrgyntraDomainModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule)
)]
public class OrgyntraEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<OrgyntraDbContext>(options =>
        {
            options.AddDefaultRepositories();
            options.AddRepository<CompanyMember, EfCoreCompanyMemberRepository>();
            options.AddRepository<Survey, EfCoreSurveyRepository>();
            options.AddRepository<SurveyInvitation, EfCoreRepository<OrgyntraDbContext, SurveyInvitation, Guid>>();
            options.AddRepository<PendingResponse, EfCorePendingResponseRepository>();
            options.AddRepository<SurveySecret, EfCoreRepository<OrgyntraDbContext, SurveySecret, Guid>>();
            options.AddRepository<SurveyResultGroup, EfCoreRepository<OrgyntraDbContext, SurveyResultGroup, Guid>>();
            options.AddRepository<SurveyTally, EfCoreRepository<OrgyntraDbContext, SurveyTally, Guid>>();
            options.AddRepository<SurveyComment, EfCoreSurveyCommentRepository>();
            options.AddRepository<AnalysisRun, EfCoreAnalysisRunRepository>();
            options.AddRepository<AuditEntry, EfCoreAuditEntryRepository>();
            options.AddRepository<CommentTopic, EfCoreRepository<OrgyntraDbContext, CommentTopic, Guid>>();
            options.AddRepository<TeamMember, EfCoreRepository<OrgyntraDbContext, TeamMember>>();
        });

        // Otherwise a department counts as changed when a member is put in it, and of two people invited to it at the
        // same moment one fails. What really changes is updated by name.
        Configure<AbpEntityChangeOptions>(options =>
        {
            options.UpdateAggregateRootWhenNavigationChanges = false;
            options.PublishEntityUpdatedEventWhenNavigationChanges = false;
        });

        Configure<AbpDbContextOptions>(options =>
            options.UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(OrgyntraDbContext.MigrationsTable)));
    }
}
