using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;
using MasterProgulov.Infrastructure.Persistence;
using MasterProgulov.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace MasterProgulov.Infrastructure.Repositories;

public sealed class EfSemesterSessionRepository : ISemesterSessionRepository
{
    private readonly MasterProgulovDbContext _dbContext;

    public EfSemesterSessionRepository(MasterProgulovDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Guid> CreateSessionAsync(
        SimulationSnapshot initialSnapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(initialSnapshot);

        var sessionEntity = new SemesterSessionEntity
        {
            Id = initialSnapshot.SessionId,
            TargetDays = initialSnapshot.TargetDays,
            DaysProcessed = initialSnapshot.DaysProcessed,
            TotalPleasure = initialSnapshot.TotalPleasure,
            IsEliminated = initialSnapshot.IsEliminated,
            Status = initialSnapshot.Status,
            CreatedAtUtc = initialSnapshot.CreatedAtUtc,
            UpdatedAtUtc = initialSnapshot.UpdatedAtUtc,
            TeacherRules = initialSnapshot.Teachers.Select(t => new TeacherRuleEntity
            {
                Id = Guid.NewGuid(),
                SessionId = initialSnapshot.SessionId,
                Subject = t.Subject,
                RuleKind = t.Rule.Kind,
                SubjectA = t.Rule.SubjectA,
                SubjectB = t.Rule.SubjectB
            }).ToList()
        };

        await _dbContext.SemesterSessions.AddAsync(sessionEntity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return sessionEntity.Id;
    }

    public async Task SaveDayAsync(
        Guid sessionId,
        DayResult dayResult,
        SimulationStatus updatedStatus,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dayResult);

        var session = await _dbContext.SemesterSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken)
            ?? throw new InvalidOperationException($"Сессия симуляции '{sessionId}' не найдена в БД.");

        var nowUtc = DateTimeOffset.UtcNow;

        session.DaysProcessed = dayResult.DayNumber;
        session.TotalPleasure = dayResult.TotalPleasure;
        session.IsEliminated = dayResult.Eliminated;
        session.Status = updatedStatus;
        session.UpdatedAtUtc = nowUtc;

        var dayId = Guid.NewGuid();
        var dayEntity = new SimulationDayEntity
        {
            Id = dayId,
            SessionId = sessionId,
            DayNumber = dayResult.DayNumber,
            PleasureGained = dayResult.PleasureGainedToday,
            TotalPleasure = dayResult.TotalPleasure,
            AveragePleasure = dayResult.AveragePleasurePerDay,
            Eliminated = dayResult.Eliminated,
            ProcessedAtUtc = nowUtc,
            SubjectOutcomes = dayResult.SubjectOutcomes.Select(o => new DaySubjectOutcomeEntity
            {
                Id = Guid.NewGuid(),
                SimulationDayId = dayId,
                Subject = o.Subject,
                WasAsked = o.WasAsked,
                StudentAttended = o.StudentAttended
            }).ToList()
        };

        await _dbContext.SimulationDays.AddAsync(dayEntity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<SimulationSnapshot?> GetSessionAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.SemesterSessions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.TeacherRules)
            .Include(s => s.Days)
                .ThenInclude(d => d.SubjectOutcomes)
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

        if (session is null)
        {
            return null;
        }

        var teachers = session.TeacherRules
            .OrderBy(r => r.Subject)
            .Select(r => new Teacher(r.Subject, new TeacherRule(r.RuleKind, r.SubjectA, r.SubjectB)))
            .ToArray();

        var orderedDays = session.Days
            .OrderBy(d => d.DayNumber)
            .ToArray();

        var askedHistory = new List<IReadOnlyDictionary<Subject, bool>>(orderedDays.Length);

        foreach (var day in orderedDays)
        {
            if (day.Eliminated)
            {
                // В день вылета сессия завершена и "вчера" больше не обновляется.
                continue;
            }

            var dayMap = Enum.GetValues<Subject>().ToDictionary(s => s, _ => false);
            foreach (var outcome in day.SubjectOutcomes)
            {
                dayMap[outcome.Subject] = outcome.WasAsked;
            }

            askedHistory.Add(dayMap);
        }

        var yesterday = askedHistory.Count > 0
            ? new Dictionary<Subject, bool>(askedHistory[^1])
            : Enum.GetValues<Subject>().ToDictionary(s => s, _ => false);

        return new SimulationSnapshot(
            SessionId: session.Id,
            TargetDays: session.TargetDays,
            DaysProcessed: session.DaysProcessed,
            TotalPleasure: session.TotalPleasure,
            IsEliminated: session.IsEliminated,
            Status: session.Status,
            Teachers: teachers,
            Yesterday: yesterday,
            AskedHistory: askedHistory,
            CreatedAtUtc: session.CreatedAtUtc,
            UpdatedAtUtc: session.UpdatedAtUtc);
    }

    public async Task<IReadOnlyList<SessionSummary>> GetResumableSessionsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.SemesterSessions
            .AsNoTracking()
            .Where(s => s.Status == SimulationStatus.InProgress)
            .OrderByDescending(s => s.UpdatedAtUtc)
            .Select(s => new SessionSummary(
                s.Id,
                s.DaysProcessed,
                s.TargetDays,
                s.TotalPleasure,
                s.Status,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .ToArrayAsync(cancellationToken);
    }
}
