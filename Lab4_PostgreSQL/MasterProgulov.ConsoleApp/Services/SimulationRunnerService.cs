using MasterProgulov.ConsoleApp.Options;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;
using MasterProgulov.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MasterProgulov.ConsoleApp.Services;

public sealed class SimulationRunnerService
{
    private readonly ISemesterSessionRepository _repository;
    private readonly IStudentStrategy _strategy;
    private readonly IRandomSource _random;
    private readonly SimulationOptions _options;
    private readonly ILogger<SimulationRunnerService> _logger;

    public SimulationRunnerService(
        ISemesterSessionRepository repository,
        IStudentStrategy strategy,
        IRandomSource random,
        IOptions<SimulationOptions> options,
        ILogger<SimulationRunnerService> logger)
    {
        _repository = repository;
        _strategy = strategy;
        _random = random;
        _options = options.Value;
        _logger = logger;
    }

    public async Task RunNewSemesterAsync(CancellationToken cancellationToken)
    {
        var teachers = TeacherFactory.CreateRandom(_random);
        var emulator = new SemesterEmulator(teachers, _strategy, _random, _options.TargetDays);

        var initialSnapshot = emulator.CreateSnapshot();
        await _repository.CreateSessionAsync(initialSnapshot, cancellationToken);

        Console.WriteLine();
        Console.WriteLine($"Создана новая сессия семестра: {emulator.SessionId}");
        Console.WriteLine("Параметры правил преподавателей сохранены в PostgreSQL (скрыты от студента).");
        Console.WriteLine("Нажмите 'Q' или Ctrl+C, чтобы остановить симуляцию и продолжить позже.");
        Console.WriteLine();

        await ExecuteSimulationLoopAsync(emulator, cancellationToken);
    }

    public async Task ResumeSemesterAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var snapshot = await _repository.GetSessionAsync(sessionId, cancellationToken);
        if (snapshot is null)
        {
            Console.WriteLine($"Сессия '{sessionId}' не найдена в базе данных.");
            return;
        }

        if (snapshot.Status != SimulationStatus.InProgress)
        {
            Console.WriteLine($"Сессия '{sessionId}' уже завершена со статусом {snapshot.Status}.");
            return;
        }

        var emulator = SemesterEmulator.Restore(snapshot, _strategy, _random);

        Console.WriteLine();
        Console.WriteLine($"Восстановлена сессия: {emulator.SessionId}");
        Console.WriteLine(
            $"Продолжаем с дня {emulator.DaysProcessed + 1}/{emulator.TargetDays} | " +
            $"Текущее удовольствие: {emulator.TotalPleasure}");
        Console.WriteLine("Нажмите 'Q' или Ctrl+C, чтобы остановить симуляцию и продолжить позже.");
        Console.WriteLine();

        await ExecuteSimulationLoopAsync(emulator, cancellationToken);
    }

    private async Task ExecuteSimulationLoopAsync(
        SemesterEmulator emulator,
        CancellationToken externalCancellationToken)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken);

        while (!emulator.IsStopped && !linkedCts.Token.IsCancellationRequested)
        {
            if (IsStopKeyPressed())
            {
                Console.WriteLine();
                Console.WriteLine("Получена команда остановки с клавиатуры.");
                break;
            }

            var result = emulator.ProcessNextDay();
            
            await _repository.SaveDayAsync(
                emulator.SessionId,
                result,
                emulator.Status,
                CancellationToken.None);

            PrintDaySummary(result, emulator.TargetDays);

            if (emulator.IsStopped)
            {
                break;
            }

            if (_options.DayDelayMs > 0)
            {
                try
                {
                    await WaitWithKeyPollingAsync(_options.DayDelayMs, linkedCts.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        PrintFinalSummary(emulator);
        _logger.LogInformation(
            "Симуляция {SessionId} остановлена на дне {Day}/{TargetDays} со статусом {Status}.",
            emulator.SessionId,
            emulator.DaysProcessed,
            emulator.TargetDays,
            emulator.Status);
    }

    private static async Task WaitWithKeyPollingAsync(int delayMs, CancellationToken cancellationToken)
    {
        var elapsed = 0;
        const int stepMs = 100;

        while (elapsed < delayMs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsStopKeyPressed())
            {
                throw new OperationCanceledException(cancellationToken);
            }

            var wait = Math.Min(stepMs, delayMs - elapsed);
            await Task.Delay(wait, cancellationToken);
            elapsed += wait;
        }
    }

    private static bool IsStopKeyPressed()
    {
        if (Console.IsInputRedirected || !Console.KeyAvailable)
        {
            return false;
        }

        var key = Console.ReadKey(intercept: true).Key;
        return key is ConsoleKey.Q or ConsoleKey.Escape;
    }

    private static void PrintDaySummary(DayResult result, int targetDays)
    {
        var skippedCount = result.SubjectOutcomes.Count(o => !o.StudentAttended);
        var askedCount = result.AskedToday.Values.Count(v => v);

        if (result.Eliminated)
        {
            Console.WriteLine(
                $"День {result.DayNumber,3}/{targetDays} | ВЫЛЕТ! Прогулял пару и был спрошен. " +
                $"Удовольствие обнулено (0). Сохранено в БД.");
            return;
        }

        Console.WriteLine(
            $"День {result.DayNumber,3}/{targetDays} | +{result.PleasureGainedToday} удов. " +
            $"(прогуляно: {skippedCount}, спросили: {askedCount}) | " +
            $"Итого: {result.TotalPleasure,4} | Среднее/день: {result.AveragePleasurePerDay:F2}");
    }

    private static void PrintFinalSummary(SemesterEmulator emulator)
    {
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------------------");
        Console.WriteLine($"Сессия: {emulator.SessionId}");
        Console.WriteLine($"Статус: {emulator.Status}");
        Console.WriteLine($"Обработано дней: {emulator.DaysProcessed}/{emulator.TargetDays}");
        Console.WriteLine($"Общее удовольствие: {emulator.TotalPleasure}");

        var avg = emulator.DaysProcessed > 0
            ? (double)emulator.TotalPleasure / emulator.DaysProcessed
            : 0.0;
        Console.WriteLine($"Среднее удовольствие в день: {avg:F2}");

        if (emulator.Status == SimulationStatus.InProgress)
        {
            Console.WriteLine(
                "Сессия приостановлена и сохранена в PostgreSQL. " +
                "Запустите приложение повторно и выберите режим '2', чтобы продолжить.");
        }

        Console.WriteLine("------------------------------------------------------------");
    }
}
