using System;
using Shouldly;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Orgyntra.Infrastructure;

public sealed record TestCompany(Guid Id, string Name, string AdminEmail, Guid AdminId);
