using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orgyntra.Data;
using Serilog;
using Serilog.Events;

namespace Orgyntra;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var builder = WebApplication.CreateBuilder(args);
            // Console only: Docker keeps the output in production.
            builder.Host.UseAutofac().UseSerilog((_, log) => log
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                .MinimumLevel.Override("OpenIddict", LogEventLevel.Warning)
                .MinimumLevel.Override("Volo.Abp", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console());
            builder.WebHost.ConfigureKestrel(server => server.AddServerHeader = false);
            await builder.AddApplicationAsync<OrgyntraHttpApiHostModule>();

            var app = builder.Build();
            var database = app.Services.GetRequiredService<DatabaseInitializer>();
            var prepareDatabase = app.Configuration.GetValue<bool>("Database:PrepareOnStartup");

            // Tables first: modules may read them while the application starts.
            if (prepareDatabase)
            {
                await database.MigrateAsync();
            }

            await app.InitializeApplicationAsync();

            if (prepareDatabase)
            {
                await database.SeedAsync();
            }

            await app.RunAsync();
            return 0;
        }
        catch (Exception exception) when (exception is not HostAbortedException)
        {
            Log.Fatal(exception, "The API stopped because of an error.");
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
