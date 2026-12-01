using MasterProgulov.Core.Models;

namespace MasterProgulov.ConsoleApp.Services;

public sealed class ConsoleInteractionService
{
    public LaunchSelection ParseArgsOrPrompt(
        string[] args,
        IReadOnlyList<SessionSummary> resumableSessions)
    {
        if (TryParseArgs(args, resumableSessions, out var parsed))
        {
            return parsed;
        }

        return PromptInteractive(resumableSessions);
    }

    private static bool TryParseArgs(
        string[] args,
        IReadOnlyList<SessionSummary> resumableSessions,
        out LaunchSelection selection)
    {
        selection = new LaunchSelection(LaunchMode.Exit);

        var modeIndex = Array.FindIndex(args, a => a.Equals("--mode", StringComparison.OrdinalIgnoreCase));
        if (modeIndex < 0 || modeIndex + 1 >= args.Length)
        {
            return false;
        }

        var modeValue = args[modeIndex + 1];
        if (modeValue.Equals("new", StringComparison.OrdinalIgnoreCase))
        {
            selection = new LaunchSelection(LaunchMode.NewSemester);
            return true;
        }

        if (modeValue.Equals("resume", StringComparison.OrdinalIgnoreCase))
        {
            var sessionIndex = Array.FindIndex(args, a => a.Equals("--session", StringComparison.OrdinalIgnoreCase));
            if (sessionIndex >= 0 && sessionIndex + 1 < args.Length &&
                Guid.TryParse(args[sessionIndex + 1], out var explicitId))
            {
                selection = new LaunchSelection(LaunchMode.ResumeSemester, explicitId);
                return true;
            }

            if (resumableSessions.Count == 0)
            {
                Console.WriteLine("Нет незавершённых сессий для продолжения.");
                selection = new LaunchSelection(LaunchMode.Exit);
                return true;
            }

            selection = new LaunchSelection(LaunchMode.ResumeSemester, resumableSessions[0].SessionId);
            return true;
        }

        return false;
    }

    private static LaunchSelection PromptInteractive(IReadOnlyList<SessionSummary> resumableSessions)
    {
        Console.WriteLine("============================================================");
        Console.WriteLine("  Мастер прогулов 80-го уровня — Лабораторная 4 (PostgreSQL)");
        Console.WriteLine("============================================================");
        Console.WriteLine("Выберите режим запуска:");
        Console.WriteLine("  1. Начать новый семестр");
        Console.WriteLine($"  2. Продолжить сохранённый (незавершённый) семестр (доступно: {resumableSessions.Count})");
        Console.WriteLine("  0. Выход");

        while (true)
        {
            Console.Write("Ваш выбор [1/2/0]: ");
            var input = Console.ReadLine()?.Trim();

            switch (input)
            {
                case "1":
                    return new LaunchSelection(LaunchMode.NewSemester);

                case "2":
                    if (resumableSessions.Count == 0)
                    {
                        Console.WriteLine("Незавершённых сессий в БД пока нет. Выберите '1', чтобы начать новый семестр.");
                        continue;
                    }

                    return SelectSessionToResume(resumableSessions);

                case "0":
                case null:
                    return new LaunchSelection(LaunchMode.Exit);

                default:
                    Console.WriteLine("Некорректный ввод. Введите 1, 2 или 0.");
                    break;
            }
        }
    }

    private static LaunchSelection SelectSessionToResume(IReadOnlyList<SessionSummary> sessions)
    {
        Console.WriteLine();
        Console.WriteLine("Незавершённые сессии в PostgreSQL:");
        for (var i = 0; i < sessions.Count; i++)
        {
            var s = sessions[i];
            Console.WriteLine(
                $"  {i + 1}. ID: {s.SessionId} | День: {s.DaysProcessed}/{s.TargetDays} | " +
                $"Удовольствие: {s.TotalPleasure} | Обновлено (UTC): {s.UpdatedAtUtc:yyyy-MM-dd HH:mm:ss}");
        }

        while (true)
        {
            Console.Write($"Выберите номер сессии [1..{sessions.Count}] (или 0 для отмены): ");
            var input = Console.ReadLine()?.Trim();

            if (input == "0" || input is null)
            {
                return new LaunchSelection(LaunchMode.Exit);
            }

            if (int.TryParse(input, out var index) && index >= 1 && index <= sessions.Count)
            {
                return new LaunchSelection(LaunchMode.ResumeSemester, sessions[index - 1].SessionId);
            }

            Console.WriteLine("Некорректный номер сессии.");
        }
    }
}
