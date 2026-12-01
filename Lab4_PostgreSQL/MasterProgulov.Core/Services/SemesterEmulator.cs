using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;

namespace MasterProgulov.Core.Services;

public sealed class SemesterEmulator
{
    public const int DefaultSemesterDays = 100;

    private readonly IReadOnlyList<Teacher> _teachers;
    private readonly IStudentStrategy _strategy;
    private readonly IRandomSource _random;
    private readonly List<IReadOnlyDictionary<Subject, bool>> _askedHistory;
    private Dictionary<Subject, bool> _yesterday;

    public Guid SessionId { get; }
    public int TargetDays { get; }
    public int DaysProcessed { get; private set; }
    public int TotalPleasure { get; private set; }
    public bool IsEliminated { get; private set; }
    public SimulationStatus Status { get; private set; }
    public bool IsStopped => Status != SimulationStatus.InProgress;
    public IReadOnlyList<Teacher> Teachers => _teachers;
    public IReadOnlyDictionary<Subject, bool> Yesterday => _yesterday;
    public IReadOnlyList<IReadOnlyDictionary<Subject, bool>> AskedHistory => _askedHistory;

    public SemesterEmulator(
        IReadOnlyList<Teacher> teachers,
        IStudentStrategy strategy,
        IRandomSource random,
        int targetDays = DefaultSemesterDays,
        Guid? sessionId = null)
    {
        ValidateTeachers(teachers);
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(random);

        if (targetDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetDays), "Длительность семестра должна быть положительной.");
        }

        SessionId = sessionId ?? Guid.NewGuid();
        TargetDays = targetDays;
        _teachers = teachers.OrderBy(t => t.Subject).ToArray();
        _strategy = strategy;
        _random = random;
        _yesterday = CreateEmptyDayMap();
        _askedHistory = new List<IReadOnlyDictionary<Subject, bool>>();
        Status = SimulationStatus.InProgress;
    }

    private SemesterEmulator(
        SimulationSnapshot snapshot,
        IStudentStrategy strategy,
        IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ValidateTeachers(snapshot.Teachers);
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(random);

        SessionId = snapshot.SessionId;
        TargetDays = snapshot.TargetDays;
        DaysProcessed = snapshot.DaysProcessed;
        TotalPleasure = snapshot.TotalPleasure;
        IsEliminated = snapshot.IsEliminated;
        Status = snapshot.Status;

        _teachers = snapshot.Teachers.OrderBy(t => t.Subject).ToArray();
        _strategy = strategy;
        _random = random;

        _yesterday = Enum.GetValues<Subject>()
            .ToDictionary(s => s, s => snapshot.Yesterday.TryGetValue(s, out var val) && val);

        _askedHistory = snapshot.AskedHistory
            .Select(dayMap => (IReadOnlyDictionary<Subject, bool>)Enum.GetValues<Subject>()
                .ToDictionary(s => s, s => dayMap.TryGetValue(s, out var val) && val))
            .ToList();
    }

    public static SemesterEmulator Restore(
        SimulationSnapshot snapshot,
        IStudentStrategy strategy,
        IRandomSource random) =>
        new(snapshot, strategy, random);

    public SimulationSnapshot CreateSnapshot(DateTimeOffset? nowUtc = null)
    {
        var timestamp = nowUtc ?? DateTimeOffset.UtcNow;
        var yesterdayCopy = new Dictionary<Subject, bool>(_yesterday);
        var historyCopy = _askedHistory
            .Select(day => (IReadOnlyDictionary<Subject, bool>)new Dictionary<Subject, bool>(day))
            .ToArray();

        return new SimulationSnapshot(
            SessionId: SessionId,
            TargetDays: TargetDays,
            DaysProcessed: DaysProcessed,
            TotalPleasure: TotalPleasure,
            IsEliminated: IsEliminated,
            Status: Status,
            Teachers: _teachers.ToArray(),
            Yesterday: yesterdayCopy,
            AskedHistory: historyCopy,
            CreatedAtUtc: timestamp,
            UpdatedAtUtc: timestamp);
    }

    public DayResult ProcessNextDay()
    {
        if (IsStopped)
        {
            throw new InvalidOperationException(
                $"Симуляция уже завершена со статусом {Status}.");
        }

        DaysProcessed++;
        var askedToday = new Dictionary<Subject, bool>(_teachers.Count);
        var outcomes = new List<DaySubjectOutcome>(_teachers.Count);
        var gainedToday = 1; // ежедневный пирожок
        var eliminatedToday = false;

        foreach (var teacher in _teachers)
        {
            var asked = teacher.Rule.ShouldAsk(_yesterday, _random);
            var attends = _strategy.WillAttend(teacher.Subject, _yesterday, _askedHistory);

            askedToday[teacher.Subject] = asked;
            outcomes.Add(new DaySubjectOutcome(teacher.Subject, asked, attends));

            if (!attends && asked)
            {
                eliminatedToday = true;
                break;
            }

            if (!attends)
            {
                gainedToday++;
            }
        }

        if (eliminatedToday)
        {
            TotalPleasure = 0;
            IsEliminated = true;
            Status = SimulationStatus.Eliminated;

            return new DayResult(
                DayNumber: DaysProcessed,
                TotalPleasure: 0,
                AveragePleasurePerDay: 0,
                Eliminated: true,
                SemesterStopped: true,
                AskedToday: askedToday,
                SubjectOutcomes: outcomes,
                PleasureGainedToday: 0);
        }

        TotalPleasure += gainedToday;

        var completedDayMap = Enum.GetValues<Subject>()
            .ToDictionary(s => s, s => askedToday.TryGetValue(s, out var val) && val);

        _yesterday = completedDayMap;
        _askedHistory.Add(new Dictionary<Subject, bool>(completedDayMap));

        if (DaysProcessed >= TargetDays)
        {
            Status = SimulationStatus.Completed;
        }

        return new DayResult(
            DayNumber: DaysProcessed,
            TotalPleasure: TotalPleasure,
            AveragePleasurePerDay: (double)TotalPleasure / DaysProcessed,
            Eliminated: false,
            SemesterStopped: IsStopped,
            AskedToday: new Dictionary<Subject, bool>(completedDayMap),
            SubjectOutcomes: outcomes,
            PleasureGainedToday: gainedToday);
    }

    private static Dictionary<Subject, bool> CreateEmptyDayMap() =>
        Enum.GetValues<Subject>().ToDictionary(s => s, _ => false);

    private static void ValidateTeachers(IReadOnlyList<Teacher> teachers)
    {
        ArgumentNullException.ThrowIfNull(teachers);
        var expectedCount = Enum.GetValues<Subject>().Length;

        if (teachers.Count != expectedCount ||
            teachers.Select(t => t.Subject).Distinct().Count() != expectedCount)
        {
            throw new ArgumentException(
                $"Должен быть ровно один преподаватель на каждый из {expectedCount} предметов.",
                nameof(teachers));
        }
    }
}
