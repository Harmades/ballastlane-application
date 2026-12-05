using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Tasked.Application.Abstractions;
using Tasked.Infrastructure.Persistence;
using Tasked.Infrastructure.Security;
using Tasked.Infrastructure.Seeding;

namespace Tasked.Infrastructure;

/// <summary>Registers the Infrastructure adapters. Keeps Npgsql out of the Api project (TR-22).</summary>
public static class DependencyInjection
{
    public const string ConnectionName = "taskdb";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddNpgsqlDataSource(ConnectionName);

        var services = builder.Services;
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ITaskRepository, TaskRepository>();
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<MigrationRunner>();
        services.AddSingleton<DemoDataSeeder>();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddOptions<JwtOptions>().Bind(builder.Configuration.GetSection(JwtOptions.SectionName)).ValidateOnStart();
        services.AddOptions<SeedOptions>().Bind(builder.Configuration.GetSection(SeedOptions.SectionName));
        return builder;
    }

    /// <summary>Applies migrations, then seeds demo data unless <c>Seed:Enabled</c> is false (TR-83).</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await services.GetRequiredService<MigrationRunner>().ApplyAsync(cancellationToken);
        if (services.GetRequiredService<IOptions<SeedOptions>>().Value.Enabled)
        {
            await services.GetRequiredService<DemoDataSeeder>().SeedAsync(cancellationToken);
        }
    }
}

/// <summary>Seed settings. <c>Seed:Enabled=false</c> turns demo data off (API tests).</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; } = true;
}
