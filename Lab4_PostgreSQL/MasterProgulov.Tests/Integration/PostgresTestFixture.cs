using MasterProgulov.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace MasterProgulov.Tests.Integration;

[SetUpFixture]
public sealed class PostgresTestFixture
{
    private static PostgreSqlContainer? _container;
    public static string ConnectionString { get; private set; } = string.Empty;

    [OneTimeSetUp]
    public async Task GlobalSetupAsync()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(TestContext.CurrentContext.TestDirectory)
            .AddJsonFile("appsettings.Testing.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var envConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION_STRING");
        var useExternal = configuration.GetValue<bool>("UseExternalDatabase");

        if (!string.IsNullOrWhiteSpace(envConnectionString))
        {
            ConnectionString = envConnectionString;
        }
        else if (useExternal)
        {
            ConnectionString = configuration.GetConnectionString("TestPostgres")
                ?? throw new InvalidOperationException("Не указана строка подключения ConnectionStrings:TestPostgres.");
        }
        else
        {
            _container = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .WithDatabase("master_progulov_test")
                .WithUsername("postgres")
                .WithPassword("postgres")
                .Build();

            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    [OneTimeTearDown]
    public async Task GlobalTeardownAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    public static MasterProgulovDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<MasterProgulovDbContext>()
            .UseNpgsql(
                ConnectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(MasterProgulovDbContext).Assembly.FullName))
            .Options;

        return new MasterProgulovDbContext(options);
    }
}
