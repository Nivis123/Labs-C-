using MasterProgulov.Core.Abstractions;
using MasterProgulov.Infrastructure.Persistence;
using MasterProgulov.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MasterProgulov.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection")
    {
        var connectionString = configuration.GetConnectionString(connectionStringName)
            ?? throw new InvalidOperationException(
                $"Строка подключения '{connectionStringName}' не найдена в конфигурации.");

        services.AddDbContext<MasterProgulovDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(MasterProgulovDbContext).Assembly.FullName)));

        services.AddScoped<ISemesterSessionRepository, EfSemesterSessionRepository>();

        return services;
    }
}
