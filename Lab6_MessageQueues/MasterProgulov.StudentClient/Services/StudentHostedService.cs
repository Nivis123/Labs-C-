using MasterProgulov.StudentClient.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MasterProgulov.StudentClient.Services;

public sealed class StudentHostedService : BackgroundService
{
    private readonly StudentSemesterRunner _runner;
    private readonly StudentClientOptions _options;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<StudentHostedService> _logger;

    public StudentHostedService(
        StudentSemesterRunner runner,
        IOptions<StudentClientOptions> options,
        IHostApplicationLifetime lifetime,
        ILogger<StudentHostedService> logger)
    {
        _runner = runner;
        _options = options.Value;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            Console.WriteLine("=== Мастер прогулов 80-го уровня — Лабораторная 6 (Очереди RabbitMQ + Барьер) ===");
            Console.WriteLine($"Запуск семестра ({_options.TotalDays} дней)...");
            Console.WriteLine();

            var summary = await _runner.RunSemesterAsync(
                totalDays: _options.TotalDays,
                dayDelayMilliseconds: _options.DayDelayMilliseconds,
                onDayCompleted: day =>
                {
                    var skipped = day.SubjectOutcomes.Count(o => !o.StudentAttended);
                    if (day.Eliminated)
                    {
                        Console.WriteLine(
                            $"День {day.DayNumber,3}: ВЫЛЕТ! Студента спросили на пропущенной паре. Удовольствие обнулено.");
                    }
                    else
                    {
                        Console.WriteLine(
                            $"День {day.DayNumber,3}: прогуляно={skipped}, +{day.PleasureGainedToday} (вкл. пирожок) | " +
                            $"Всего={day.TotalPleasure,3} | Среднее={day.AveragePleasurePerDay:F2}");
                    }
                },
                cancellationToken: stoppingToken);

            Console.WriteLine();
            Console.WriteLine("=== Итоги семестра ===");
            Console.WriteLine($"Сессия:                       {summary.SessionId}");
            Console.WriteLine($"Пройдено дней:                {summary.DaysProcessed}");
            Console.WriteLine($"Статус:                       {(summary.Eliminated ? "ВЫЛЕТЕЛ" : "УСПЕШНО ЗАВЕРШЁН")}");
            Console.WriteLine($"Общее удовольствие:           {summary.TotalPleasure}");
            Console.WriteLine($"Среднее удовольствие в день:  {summary.AveragePleasurePerDay:F2}");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Не удалось связаться с одним из микросервисов. Убедитесь, что RabbitMQ, HistoryService и все 6 TeacherService запущены.");
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            Console.WriteLine("Выполнение прервано пользователем.");
        }
        finally
        {
            _lifetime.StopApplication();
        }
    }
}
