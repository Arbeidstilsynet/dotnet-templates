using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// ReSharper disable once CheckNamespace
namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.DependencyInjection;

/// <summary>
/// Holds the details that your Domain.Logic needs in order to access the infrastructure. ConnectionStrings, BaseUrls, ApiKeys etc. go here.
/// </summary>
public record InfrastructureConfiguration
{
    [Required]
    public required string ConnectionString { get; init; }
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        InfrastructureConfiguration infrastructureConfiguration
    )
    {
        services.AddScoped<ISakRepository, SakRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SakDbContext>());
        services.AddSingleton(infrastructureConfiguration);
        services.AddScoped<IDatabaseMigrationService, DatabaseMigrationService>();
        services.AddDbContext<SakDbContext>(opt =>
        {
            opt.UseNpgsql(
                infrastructureConfiguration.ConnectionString,
                options =>
                {
                    options.MigrationsHistoryTable("ef_migrations_history");
                }
            );
        });
        services.AddMapper();

        return services;
    }

    public static IHealthChecksBuilder AddInfrastructureHealthChecks(
        this IHealthChecksBuilder healthCheckBuilder
    )
    {
        return healthCheckBuilder.AddDbContextCheck<SakDbContext>();
    }

    private static IServiceCollection AddMapper(this IServiceCollection services)
    {
        var existingConfig = services
            .Select(s => s.ImplementationInstance)
            .OfType<TypeAdapterConfig>()
            .FirstOrDefault();

        if (existingConfig == null)
        {
            var config = new TypeAdapterConfig()
            {
                RequireExplicitMapping = false,
                RequireDestinationMemberSource = true,
            };
            config.Scan(Assembly.GetExecutingAssembly());
            services.AddSingleton(config);
            services.AddScoped<IMapper, ServiceMapper>();
        }
        else
        {
            existingConfig.Scan(Assembly.GetExecutingAssembly());
        }

        return services;
    }
}
