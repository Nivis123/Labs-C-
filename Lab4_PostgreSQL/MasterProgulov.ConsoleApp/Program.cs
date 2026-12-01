using MasterProgulov.ConsoleApp.Options;
using MasterProgulov.ConsoleApp.Services;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Services;
using MasterProgulov.Infrastructure;
using MasterProgulov.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddEnvironmentVariables();

builder.Services.Configure<SimulationOptions>(
    builder.Configuration.GetSection(SimulationOptions.SectionName));

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddSingleton<IRandomSource, SystemRandomSource>();
builder.Services.AddSingleton<IStudentStrategy>(sp =>
{
    var options = sp.GetRequiredService<IOptions<SimulationOptions>>().Value;
    return new ObservationalStudentStrategy(options.MinObservationDays);
});
builder.Services.AddSingleton<ConsoleInteractionService>();
builder.Services.AddScoped<SimulationRunnerService>();

using var host = builder.Build();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    using var scope = host.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MasterProgulovDbContext>();
    await dbContext.Database.MigrateAsync(cts.Token);

    var repository = scope.ServiceProvider.GetRequiredService<ISemesterSessionRepository>();
    var interaction = scope.ServiceProvider.GetRequiredService<ConsoleInteractionService>();
    var runner = scope.ServiceProvider.GetRequiredService<SimulationRunnerService>();

    var resumableSessions = await repository.GetResumableSessionsAsync(cts.Token);
    var selection = interaction.ParseArgsOrPrompt(args, resumableSessions);

    switch (selection.Mode)
    {
        case LaunchMode.NewSemester:
            await runner.RunNewSemesterAsync(cts.Token);
            break;

        case LaunchMode.ResumeSemester when selection.SessionId.HasValue:
            await runner.ResumeSemesterAsync(selection.SessionId.Value, cts.Token);
            break;

        default:
            Console.WriteLine("Выход из приложения.");
            break;
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Работа приложения прервана пользователем.");
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка выполнения: {ex.Message}");
    Console.Error.WriteLine("Убедитесь, что PostgreSQL запущен (например, через 'docker compose up -d') и строка подключения в appsettings.json корректна.");
    Environment.ExitCode = 1;
}
