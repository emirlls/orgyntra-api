using Microsoft.Extensions.DependencyInjection;
using System;
using Orgyntra.Companies;
using Orgyntra.Participation;
using Orgyntra.Responses;
using Orgyntra.Surveys;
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
            options.AddRepository<SurveyComment, EfCoreRepository<OrgyntraDbContext, SurveyComment, Guid>>();
            options.AddRepository<TeamMember, EfCoreRepository<OrgyntraDbContext, TeamMember>>();
        });

        Configure<AbpDbContextOptions>(options =>
            options.UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(OrgyntraDbContext.MigrationsTable)));
    }
}
