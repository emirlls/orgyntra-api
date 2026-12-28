using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Orgyntra.Infrastructure;

public class ClosedSignUpApiFactory : ApiFactory
{
    protected override bool SignUpIsOpen => false;
}
