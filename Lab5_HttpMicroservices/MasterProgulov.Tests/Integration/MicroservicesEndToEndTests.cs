using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;
using MasterProgulov.Core.Services;
using MasterProgulov.StudentClient.Abstractions;
using MasterProgulov.StudentClient.Services;
using MasterProgulov.TeacherService.Abstractions;
using MasterProgulov.TeacherService.Options;
using MasterProgulov.TeacherService.Services;
using MasterProgulov.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace MasterProgulov.Tests.Integration;

[TestFixture]
public sealed class MicroservicesEndToEndTests
{
    private WebApplicationFactory<MasterProgulov.HistoryService.Controllers.HistoryController> _historyFactory = null!;
    private HttpClient _historyHttpClient = null!;
    private Dictionary<Subject, WebApplicationFactory<MasterProgulov.TeacherService.Controllers.LessonController>> _teacherFactories = null!;
    private Dictionary<Subject, HttpClient> _teacherHttpClients = null!;

    [SetUp]
    public void SetUp()
    {
        _historyFactory = new WebApplicationFactory<MasterProgulov.HistoryService.Controllers.HistoryController>();
        _historyHttpClient = _historyFactory.CreateClient();

        _teacherFactories = new Dictionary<Subject, WebApplicationFactory<MasterProgulov.TeacherService.Controllers.LessonController>>();
        _teacherHttpClients = new Dictionary<Subject, HttpClient>();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var client in _teacherHttpClients.Values)
        {
            client.Dispose();
        }

        foreach (var factory in _teacherFactories.Values)
        {
            factory.Dispose();
        }

        _historyHttpClient.Dispose();
        _historyFactory.Dispose();
    }

    [Test]
    public async Task FullSemester_AllSixTeachersAndHistoryService_AdaptiveStrategyCompletesWithoutElimination()
    {
        // Настраиваем 6 детерминированных преподавателей (все 3 типа правил покрыты, RandomHalf имеет фиксированный seed).
        var rules = new Dictionary<Subject, TeacherRule>
        {
            [Subject.Calculus] = new(TeacherRuleKind.AskedYesterdayForSubject, Subject.Calculus, Subject.English),
            [Subject.LinearAlgebra] = new(TeacherRuleKind.AskedYesterdayForSubject, Subject.Calculus, Subject.Physics),
            [Subject.DiscreteMath] = new(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Calculus, Subject.LinearAlgebra),
            [Subject.Programming] = new(TeacherRuleKind.AskedYesterdayForSubject, Subject.DiscreteMath, Subject.English),
            [Subject.Physics] = new(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Programming, Subject.English),
            [Subject.English] = new(TeacherRuleKind.RandomHalf, Subject.Calculus, Subject.Physics)
        };

        StartTeachers(rules, seed: 42);

        var teacherClient = new InMemoryRoutingTeacherClient(_teacherHttpClients);
        var runner = new StudentSemesterRunner(teacherClient, new ObservationalStudentStrategy(minObservationDays: 6));

        var summary = await runner.RunSemesterAsync(totalDays: 30);

        Assert.Multiple(() =>
        {
            Assert.That(summary.Eliminated, Is.False);
            Assert.That(summary.DaysProcessed, Is.EqualTo(30));
            // Как минимум 30 пирожков + заметное число безопасно прогулянных детерминированных пар.
            Assert.That(summary.TotalPleasure, Is.GreaterThan(30));
            Assert.That(summary.AveragePleasurePerDay, Is.GreaterThan(1.0));
        });
    }

    [Test]
    public async Task SkippingWhenAsked_EliminatesStudentAndResetsPleasure()
    {
        // Все преподаватели имеют RandomHalf, а SequenceRandomSource на 1-м шаге вернёт 0.1 (< 0.5 -> спросят).
        var rules = Enum.GetValues<Subject>()
            .ToDictionary(s => s, _ => new TeacherRule(TeacherRuleKind.RandomHalf, Subject.Calculus, Subject.English));

        StartTeachers(rules, fixedRandom: new SequenceRandomSource(doubles: new[] { 0.1 }));

        var teacherClient = new InMemoryRoutingTeacherClient(_teacherHttpClients);
        var runner = new StudentSemesterRunner(teacherClient, new FixedStrategy(alwaysAttend: false));

        var summary = await runner.RunSemesterAsync(totalDays: 10);

        Assert.Multiple(() =>
        {
            Assert.That(summary.Eliminated, Is.True);
            Assert.That(summary.DaysProcessed, Is.EqualTo(1));
            Assert.That(summary.TotalPleasure, Is.EqualTo(0));
        });
    }

    private void StartTeachers(
        IReadOnlyDictionary<Subject, TeacherRule> rules,
        int? seed = null,
        IRandomSource? fixedRandom = null)
    {
        foreach (var (subject, rule) in rules)
        {
            var factory = new WebApplicationFactory<MasterProgulov.TeacherService.Controllers.LessonController>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseEnvironment("Testing");
                    builder.ConfigureServices(services =>
                    {
                        services.Configure<TeacherServiceOptions>(opts =>
                        {
                            opts.Subject = subject;
                            opts.FixedRuleKind = rule.Kind;
                            opts.FixedSubjectA = rule.SubjectA;
                            opts.FixedSubjectB = rule.SubjectB;
                            opts.Seed = seed;
                        });

                        if (fixedRandom is not null)
                        {
                            services.RemoveAll<IRandomSource>();
                            services.AddSingleton(fixedRandom);
                        }

                        services.RemoveAll<IHistoryClient>();
                        services.AddSingleton<IHistoryClient>(_ => new HistoryHttpClient(_historyHttpClient));
                    });
                });

            _teacherFactories[subject] = factory;
            _teacherHttpClients[subject] = factory.CreateClient();
        }
    }

    private sealed class InMemoryRoutingTeacherClient : ITeacherClient
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IReadOnlyDictionary<Subject, HttpClient> _clients;

        public InMemoryRoutingTeacherClient(IReadOnlyDictionary<Subject, HttpClient> clients)
        {
            _clients = clients;
        }

        public async Task<LessonAttendResponse> AttendLessonAsync(
            Subject subject,
            LessonAttendRequest request,
            CancellationToken cancellationToken = default)
        {
            using var response = await _clients[subject].PostAsJsonAsync(
                "/api/lesson/attend",
                request,
                JsonOptions,
                cancellationToken);

            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<LessonAttendResponse>(JsonOptions, cancellationToken))!;
        }
    }
}
