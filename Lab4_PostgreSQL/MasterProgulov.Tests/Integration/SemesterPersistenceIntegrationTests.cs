using MasterProgulov.Core.Models;
using MasterProgulov.Core.Services;
using MasterProgulov.Infrastructure.Repositories;
using MasterProgulov.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace MasterProgulov.Tests.Integration;

[TestFixture]
[Category("Integration")]
public sealed class SemesterPersistenceIntegrationTests
{
    [SetUp]
    public async Task CleanDatabaseAsync()
    {
        await using var dbContext = PostgresTestFixture.CreateDbContext();
        await dbContext.SemesterSessions.ExecuteDeleteAsync();
    }

    private static IReadOnlyList<Teacher> CreateMixedTeachers() =>
        new[]
        {
            new Teacher(Subject.Calculus, new TeacherRule(TeacherRuleKind.RandomHalf, Subject.Calculus, Subject.Physics)),
            new Teacher(Subject.LinearAlgebra, new TeacherRule(TeacherRuleKind.AskedYesterdayForSubject, Subject.Calculus, Subject.English)),
            new Teacher(Subject.DiscreteMath, new TeacherRule(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Calculus, Subject.LinearAlgebra)),
            new Teacher(Subject.Programming, new TeacherRule(TeacherRuleKind.AskedYesterdayForSubject, Subject.DiscreteMath, Subject.Calculus)),
            new Teacher(Subject.Physics, new TeacherRule(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Programming, Subject.English)),
            new Teacher(Subject.English, new TeacherRule(TeacherRuleKind.RandomHalf, Subject.English, Subject.DiscreteMath))
        };

    [TestCase(1)]
    [TestCase(7)]
    [TestCase(25)]
    public async Task SaveAndRestoreAtDayD_RestoresIdenticalRulesProgressAndYesterdayState(int stopDay)
    {
        var teachers = CreateMixedTeachers();
        var randomSequence = Enumerable.Range(0, 500)
            .Select(i => (i % 2 == 0) ? 0.25 : 0.75)
            .ToArray();

        var strategy = new ObservationalStudentStrategy(minObservationDays: 6);
        var emulator = new SemesterEmulator(
            teachers,
            strategy,
            new SequenceRandomSource(randomSequence),
            targetDays: 100);

        // 1. Сохраняем начальную сессию и прогоняем d дней с сохранением каждого дня в PostgreSQL.
        await using (var writeContext = PostgresTestFixture.CreateDbContext())
        {
            var writeRepo = new EfSemesterSessionRepository(writeContext);
            await writeRepo.CreateSessionAsync(emulator.CreateSnapshot());

            for (var day = 0; day < stopDay; day++)
            {
                var result = emulator.ProcessNextDay();
                await writeRepo.SaveDayAsync(emulator.SessionId, result, emulator.Status);
            }
        }

        // 2. Восстанавливаем состояние из совершенно нового DbContext (без кэша EF ChangeTracker).
        SimulationSnapshot? restoredSnapshot;
        await using (var readContext = PostgresTestFixture.CreateDbContext())
        {
            var readRepo = new EfSemesterSessionRepository(readContext);
            restoredSnapshot = await readRepo.GetSessionAsync(emulator.SessionId);
        }

        Assert.That(restoredSnapshot, Is.Not.Null);

        var restoredEmulator = SemesterEmulator.Restore(
            restoredSnapshot!,
            strategy,
            new SequenceRandomSource(randomSequence));

        // 3. Проверяем полную идентичность состояния на дне d.
        Assert.That(restoredEmulator.SessionId, Is.EqualTo(emulator.SessionId));
        Assert.That(restoredEmulator.TargetDays, Is.EqualTo(emulator.TargetDays));
        Assert.That(restoredEmulator.DaysProcessed, Is.EqualTo(stopDay));
        Assert.That(restoredEmulator.TotalPleasure, Is.EqualTo(emulator.TotalPleasure));
        Assert.That(restoredEmulator.IsEliminated, Is.EqualTo(emulator.IsEliminated));
        Assert.That(restoredEmulator.Status, Is.EqualTo(SimulationStatus.InProgress));
        Assert.That(restoredEmulator.IsStopped, Is.False);

        // Идентичность всех 6 сгенерированных правил преподавателей.
        Assert.That(restoredEmulator.Teachers, Is.EqualTo(emulator.Teachers));

        // Идентичность состояния "вчера" по всем 6 предметам.
        Assert.That(restoredEmulator.Yesterday, Is.EqualTo(emulator.Yesterday));

        // Идентичность полной истории наблюдений за дни 1..d.
        Assert.That(restoredEmulator.AskedHistory.Count, Is.EqualTo(stopDay));
        for (var i = 0; i < stopDay; i++)
        {
            Assert.That(restoredEmulator.AskedHistory[i], Is.EqualTo(emulator.AskedHistory[i]));
        }
    }

    [Test]
    public async Task RestoredSimulation_ContinuesIdenticallyToUninterruptedRun()
    {
        const int splitDay = 12;
        const int totalSimulatedDays = 25;

        var teachers = CreateMixedTeachers();
        var strategy = new ObservationalStudentStrategy(minObservationDays: 5);

        // Детерминированный поток случайных чисел (используется 2 раза за день — по 2 RandomHalf преподавателя).
        var randomDoubles = Enumerable.Range(0, 200)
            .Select(i => (i % 3 == 0) ? 0.2 : 0.8)
            .ToArray();

        // Эталонный непрерывный прогон с дня 1 по 25.
        var baselineEmulator = new SemesterEmulator(
            teachers,
            strategy,
            new SequenceRandomSource(randomDoubles),
            targetDays: 100);

        var baselineResults = new List<DayResult>();
        for (var i = 0; i < totalSimulatedDays; i++)
        {
            baselineResults.Add(baselineEmulator.ProcessNextDay());
        }

        // Тестируемый прогон: дни 1..12 -> сохранение в PostgreSQL -> восстановление -> дни 13..25.
        var sharedRandom = new SequenceRandomSource(randomDoubles);
        var firstPartEmulator = new SemesterEmulator(teachers, strategy, sharedRandom, targetDays: 100);

        await using (var dbContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(dbContext);
            await repo.CreateSessionAsync(firstPartEmulator.CreateSnapshot());

            for (var i = 0; i < splitDay; i++)
            {
                var dayResult = firstPartEmulator.ProcessNextDay();
                await repo.SaveDayAsync(firstPartEmulator.SessionId, dayResult, firstPartEmulator.Status);
            }
        }

        SimulationSnapshot? loadedSnapshot;
        await using (var dbContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(dbContext);
            loadedSnapshot = await repo.GetSessionAsync(firstPartEmulator.SessionId);
        }

        Assert.That(loadedSnapshot, Is.Not.Null);

        var resumedEmulator = SemesterEmulator.Restore(loadedSnapshot!, strategy, sharedRandom);
        var resumedResults = new List<DayResult>();

        await using (var dbContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(dbContext);
            for (var i = splitDay; i < totalSimulatedDays; i++)
            {
                var dayResult = resumedEmulator.ProcessNextDay();
                await repo.SaveDayAsync(resumedEmulator.SessionId, dayResult, resumedEmulator.Status);
                resumedResults.Add(dayResult);
            }
        }

        // Сравниваем результаты каждого дня после восстановления (дни 13..25).
        for (var idx = 0; idx < resumedResults.Count; idx++)
        {
            var expected = baselineResults[splitDay + idx];
            var actual = resumedResults[idx];

            Assert.That(actual.DayNumber, Is.EqualTo(expected.DayNumber));
            Assert.That(actual.TotalPleasure, Is.EqualTo(expected.TotalPleasure));
            Assert.That(actual.PleasureGainedToday, Is.EqualTo(expected.PleasureGainedToday));
            Assert.That(actual.AveragePleasurePerDay, Is.EqualTo(expected.AveragePleasurePerDay).Within(1e-9));
            Assert.That(actual.Eliminated, Is.EqualTo(expected.Eliminated));
            Assert.That(actual.AskedToday, Is.EqualTo(expected.AskedToday));
        }

        Assert.That(resumedEmulator.TotalPleasure, Is.EqualTo(baselineEmulator.TotalPleasure));
        Assert.That(resumedEmulator.Yesterday, Is.EqualTo(baselineEmulator.Yesterday));
    }

    [Test]
    public async Task EliminatedSession_PersistsZeroPleasureAndIsNotResumable()
    {
        var teachers = Enum.GetValues<Subject>()
            .Select(s => new Teacher(s, new TeacherRule(TeacherRuleKind.RandomHalf)))
            .ToArray();

        // День 1: никто не спросил, студент прогулял всё (+7 удовольствия).
        // День 2: первый преподаватель спросил, студент прогулял -> вылет, обнуление до 0.
        var random = new SequenceRandomSource(new[]
        {
            0.9, 0.9, 0.9, 0.9, 0.9, 0.9,
            0.1, 0.9, 0.9, 0.9, 0.9, 0.9
        });

        var emulator = new SemesterEmulator(
            teachers,
            new FixedStrategy((_, _) => false),
            random,
            targetDays: 100);

        await using (var dbContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(dbContext);
            await repo.CreateSessionAsync(emulator.CreateSnapshot());

            var day1 = emulator.ProcessNextDay();
            await repo.SaveDayAsync(emulator.SessionId, day1, emulator.Status);

            var day2 = emulator.ProcessNextDay();
            await repo.SaveDayAsync(emulator.SessionId, day2, emulator.Status);
        }

        await using (var readContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(readContext);
            var snapshot = await repo.GetSessionAsync(emulator.SessionId);
            var resumable = await repo.GetResumableSessionsAsync();

            Assert.That(snapshot, Is.Not.Null);
            Assert.That(snapshot!.IsEliminated, Is.True);
            Assert.That(snapshot.TotalPleasure, Is.Zero);
            Assert.That(snapshot.DaysProcessed, Is.EqualTo(2));
            Assert.That(snapshot.Status, Is.EqualTo(SimulationStatus.Eliminated));
            Assert.That(resumable, Is.Empty);

            var restored = SemesterEmulator.Restore(snapshot, new FixedStrategy((_, _) => true), random);
            Assert.Throws<InvalidOperationException>(() => restored.ProcessNextDay());
        }
    }

    [Test]
    public async Task CompletedSession_IsNotListedAsResumable()
    {
        const int shortSemesterDays = 5;
        var teachers = CreateMixedTeachers();
        var random = new SequenceRandomSource(Enumerable.Repeat(0.9, 100));
        var emulator = new SemesterEmulator(
            teachers,
            new FixedStrategy((_, _) => true),
            random,
            targetDays: shortSemesterDays);

        await using (var dbContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(dbContext);
            await repo.CreateSessionAsync(emulator.CreateSnapshot());

            while (!emulator.IsStopped)
            {
                var dayResult = emulator.ProcessNextDay();
                await repo.SaveDayAsync(emulator.SessionId, dayResult, emulator.Status);
            }
        }

        await using (var readContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(readContext);
            var snapshot = await repo.GetSessionAsync(emulator.SessionId);
            var resumable = await repo.GetResumableSessionsAsync();

            Assert.That(snapshot, Is.Not.Null);
            Assert.That(snapshot!.Status, Is.EqualTo(SimulationStatus.Completed));
            Assert.That(snapshot.DaysProcessed, Is.EqualTo(shortSemesterDays));
            Assert.That(snapshot.TotalPleasure, Is.EqualTo(shortSemesterDays));
            Assert.That(resumable, Is.Empty);
        }
    }

    [Test]
    public async Task MultipleSessions_AreIsolatedAndListedInResumableOrder()
    {
        var teachers1 = CreateMixedTeachers();
        var teachers2 = Enum.GetValues<Subject>()
            .Select(s => new Teacher(s, new TeacherRule(TeacherRuleKind.AskedYesterdayForSubject, Subject.English, Subject.Calculus)))
            .ToArray();

        var emulator1 = new SemesterEmulator(teachers1, new FixedStrategy((_, _) => true), new SequenceRandomSource());
        var emulator2 = new SemesterEmulator(teachers2, new FixedStrategy((_, _) => true), new SequenceRandomSource());

        await using (var dbContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(dbContext);
            await repo.CreateSessionAsync(emulator1.CreateSnapshot());
            await repo.CreateSessionAsync(emulator2.CreateSnapshot());

            var d1 = emulator1.ProcessNextDay();
            await repo.SaveDayAsync(emulator1.SessionId, d1, emulator1.Status);

            var d2a = emulator2.ProcessNextDay();
            await repo.SaveDayAsync(emulator2.SessionId, d2a, emulator2.Status);
            var d2b = emulator2.ProcessNextDay();
            await repo.SaveDayAsync(emulator2.SessionId, d2b, emulator2.Status);
        }

        await using (var readContext = PostgresTestFixture.CreateDbContext())
        {
            var repo = new EfSemesterSessionRepository(readContext);
            var resumable = await repo.GetResumableSessionsAsync();

            Assert.That(resumable.Count, Is.EqualTo(2));

            var restored1 = await repo.GetSessionAsync(emulator1.SessionId);
            var restored2 = await repo.GetSessionAsync(emulator2.SessionId);

            Assert.That(restored1!.DaysProcessed, Is.EqualTo(1));
            Assert.That(restored2!.DaysProcessed, Is.EqualTo(2));
            Assert.That(restored1.Teachers, Is.EqualTo(emulator1.Teachers));
            Assert.That(restored2.Teachers, Is.EqualTo(emulator2.Teachers));
        }
    }
}
