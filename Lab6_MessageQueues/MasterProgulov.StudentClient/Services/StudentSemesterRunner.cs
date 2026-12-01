using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;
using MasterProgulov.StudentClient.Abstractions;
using MasterProgulov.StudentClient.Models;

namespace MasterProgulov.StudentClient.Services;

public sealed class StudentSemesterRunner
{
    private readonly ITeacherClient _teacherClient;
    private readonly IStudentStrategy _strategy;

    public StudentSemesterRunner(
        ITeacherClient teacherClient,
        IStudentStrategy strategy)
    {
        _teacherClient = teacherClient;
        _strategy = strategy;
    }

    public async Task<SemesterSummary> RunSemesterAsync(
        int totalDays,
        int dayDelayMilliseconds = 0,
        Guid? sessionId = null,
        Action<DayResult>? onDayCompleted = null,
        CancellationToken cancellationToken = default)
    {
        if (totalDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalDays), "Количество дней должно быть > 0.");
        }

        var sid = sessionId ?? Guid.NewGuid();
        var subjects = Enum.GetValues<Subject>();
        var yesterday = subjects.ToDictionary(s => s, _ => false);
        var askedHistory = new List<IReadOnlyDictionary<Subject, bool>>(totalDays);
        var dayResults = new List<DayResult>(totalDays);

        var totalPleasure = 0;
        var eliminated = false;
        var daysProcessed = 0;

        for (var day = 1; day <= totalDays; day++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            daysProcessed = day;
            var askedToday = new Dictionary<Subject, bool>(subjects.Length);
            var outcomes = new List<DaySubjectOutcome>(subjects.Length);
            var gainedToday = 1; // ежедневный пирожок
            var eliminatedToday = false;

            foreach (var subject in subjects)
            {
                var willAttend = _strategy.WillAttend(subject, yesterday, askedHistory);
                var response = await _teacherClient.AttendLessonAsync(
                    subject,
                    new LessonAttendRequest(sid, day, willAttend),
                    cancellationToken);

                askedToday[subject] = response.WasAsked;
                outcomes.Add(new DaySubjectOutcome(subject, response.WasAsked, willAttend));

                if (response.Eliminated)
                {
                    eliminatedToday = true;
                    break;
                }

                if (!willAttend)
                {
                    gainedToday++;
                }
            }

            if (eliminatedToday)
            {
                totalPleasure = 0;
                eliminated = true;

                var eliminatedDay = new DayResult(
                    DayNumber: day,
                    TotalPleasure: 0,
                    AveragePleasurePerDay: 0,
                    Eliminated: true,
                    SemesterStopped: true,
                    AskedToday: askedToday,
                    SubjectOutcomes: outcomes,
                    PleasureGainedToday: 0);

                dayResults.Add(eliminatedDay);
                onDayCompleted?.Invoke(eliminatedDay);
                break;
            }

            totalPleasure += gainedToday;

            var completedDayMap = subjects.ToDictionary(
                s => s,
                s => askedToday.TryGetValue(s, out var val) && val);

            yesterday = completedDayMap;
            askedHistory.Add(new Dictionary<Subject, bool>(completedDayMap));

            var dayResult = new DayResult(
                DayNumber: day,
                TotalPleasure: totalPleasure,
                AveragePleasurePerDay: (double)totalPleasure / day,
                Eliminated: false,
                SemesterStopped: day >= totalDays,
                AskedToday: new Dictionary<Subject, bool>(completedDayMap),
                SubjectOutcomes: outcomes,
                PleasureGainedToday: gainedToday);

            dayResults.Add(dayResult);
            onDayCompleted?.Invoke(dayResult);

            if (dayDelayMilliseconds > 0 && day < totalDays)
            {
                await Task.Delay(dayDelayMilliseconds, cancellationToken);
            }
        }

        var average = daysProcessed > 0 ? (double)totalPleasure / daysProcessed : 0;

        return new SemesterSummary(
            SessionId: sid,
            DaysProcessed: daysProcessed,
            TotalPleasure: totalPleasure,
            AveragePleasurePerDay: average,
            Eliminated: eliminated,
            Days: dayResults);
    }
}
