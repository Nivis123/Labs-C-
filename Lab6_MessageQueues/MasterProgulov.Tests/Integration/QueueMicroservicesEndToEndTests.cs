using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using MasterProgulov.Contracts.Events;
using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Models;
using MasterProgulov.Core.Services;
using MasterProgulov.HistoryService.Abstractions;
using MasterProgulov.HistoryService.Options;
using MasterProgulov.Messaging.Abstractions;
using MasterProgulov.StudentClient.Abstractions;
using MasterProgulov.StudentClient.Services;
using MasterProgulov.TeacherService.Abstractions;
using MasterProgulov.TeacherService.Options;
using MasterProgulov.TeacherService.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace MasterProgulov.Tests.Integration;

[TestFixture]
public sealed class QueueMicroservicesEndToEndTests
{
    private WebApplicationFactory<MasterProgulov.HistoryService.Controllers.HistoryController> _historyFactory = null!;
    private HttpClient _historyHttpClient = null!;
    private Dictionary<Subject, WebApplicationFactory<MasterProgulov.TeacherService.Controllers.LessonController>> _teacherFactories = null!;
    private Dictionary<Subject, HttpClient> _teacherHttpClients = null!;
    private DelayedInMemoryQueueBroker _broker = null!;

    [SetUp]
    public void SetUp()
    {
        _historyFactory = new WebApplicationFactory<MasterProgulov.HistoryService.Controllers.HistoryController>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.Configure<HistoryServiceOptions>(opts =>
                    {
                        opts.EnableRabbitMqConsumer = false;
                        opts.WaitTimeoutSeconds = 10;
                    });
                });
            });

        _historyHttpClient = _historyFactory.CreateClient();
        var barrierStore = _historyFactory.Services.GetRequiredService<IHistoryBarrierStore>();


        _broker = new DelayedInMemoryQueueBroker(barrierStore, deliveryDelay: TimeSpan.FromMilliseconds(40));

        _teacherFactories = new Dictionary<Subject, WebApplicationFactory<MasterProgulov.TeacherService.Controllers.LessonController>>();
        _teacherHttpClients = new Dictionary<Subject, HttpClient>();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _broker.DisposeAsync();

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
    public async Task FullSemester_WithDelayedAsyncQueue_BarrierGuaranteesConsistentYesterdayReads()
    {
        // Настраиваем цепочку зависимостей между предметами:
        // English (RandomHalf) -> Physics (AskedYesterday English) -> Programming (Xor Physics, English) и т.д.
        var rules = new Dictionary<Subject, TeacherRule>
        {
            [Subject.Calculus] = new(TeacherRuleKind.AskedYesterdayForSubject, Subject.English, Subject.Physics),
            [Subject.LinearAlgebra] = new(TeacherRuleKind.AskedYesterdayForSubject, Subject.Calculus, Subject.English),
            [Subject.DiscreteMath] = new(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Calculus, Subject.LinearAlgebra),
            [Subject.Programming] = new(TeacherRuleKind.AskedYesterdayForSubject, Subject.DiscreteMath, Subject.English),
            [Subject.Physics] = new(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Programming, Subject.Calculus),
            [Subject.English] = new(TeacherRuleKind.RandomHalf, Subject.Calculus, Subject.Physics)
        };

        StartTeachers(rules, seed: 123);

        var teacherClient = new InMemoryRoutingTeacherClient(_teacherHttpClients);
        var runner = new StudentSemesterRunner(teacherClient, new ObservationalStudentStrategy(minObservationDays: 6));

        var summary = await runner.RunSemesterAsync(totalDays: 15);

        Assert.Multiple(() =>
        {
            Assert.That(summary.Eliminated, Is.False);
            Assert.That(summary.DaysProcessed, Is.EqualTo(15));
            Assert.That(summary.TotalPleasure, Is.GreaterThan(15));

            // Проверяем, что цепочка правил сработала строго детерминированно без единой гонки:
            // На каждый день d >= 2: Calculus(d) == English(d-1), LinearAlgebra(d) == Calculus(d-1).
            for (var i = 1; i < summary.Days.Count; i++)
            {
                var prev = summary.Days[i - 1].AskedToday;
                var curr = summary.Days[i].AskedToday;

                Assert.That(curr[Subject.Calculus], Is.EqualTo(prev[Subject.English]),
                    $"Нарушение консистентности Calculus на дне {i + 1}");
                Assert.That(curr[Subject.LinearAlgebra], Is.EqualTo(prev[Subject.Calculus]),
                    $"Нарушение консистентности LinearAlgebra на дне {i + 1}");
                Assert.That(curr[Subject.DiscreteMath], Is.EqualTo(prev[Subject.Calculus] != prev[Subject.LinearAlgebra]),
                    $"Нарушение консистентности DiscreteMath (XOR) на дне {i + 1}");
            }
        });
    }

    private void StartTeachers(IReadOnlyDictionary<Subject, TeacherRule> rules, int seed)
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

                        services.RemoveAll<IHistoryClient>();
                        services.AddSingleton<IHistoryClient>(_ => new HistoryHttpClient(_historyHttpClient));

                        services.RemoveAll<IHistoryEventPublisher>();
                        services.AddSingleton<IHistoryEventPublisher>(_broker);
                    });
                });

            _teacherFactories[subject] = factory;
            _teacherHttpClients[subject] = factory.CreateClient();
        }
    }

    private sealed class DelayedInMemoryQueueBroker : IHistoryEventPublisher, IAsyncDisposable
    {
        private readonly Channel<SubjectAskedEvent> _channel = Channel.CreateUnbounded<SubjectAskedEvent>();
        private readonly IHistoryBarrierStore _store;
        private readonly TimeSpan _deliveryDelay;
        private readonly CancellationTokenSource _cts = new();
        private readonly Task _consumerLoop;

        public DelayedInMemoryQueueBroker(IHistoryBarrierStore store, TimeSpan deliveryDelay)
        {
            _store = store;
            _deliveryDelay = deliveryDelay;
            _consumerLoop = Task.Run(ConsumeAsync);
        }

        public async Task PublishAsync(SubjectAskedEvent message, CancellationToken cancellationToken = default)
        {
            await _channel.Writer.WriteAsync(message, cancellationToken);
        }

        private async Task ConsumeAsync()
        {
            try
            {
                await foreach (var evt in _channel.Reader.ReadAllAsync(_cts.Token))
                {
                    await Task.Delay(_deliveryDelay, _cts.Token);
                    _store.Record(evt.SessionId, evt.DayNumber, evt.Subject, evt.WasAsked);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        public async ValueTask DisposeAsync()
        {
            _channel.Writer.TryComplete();
            await _cts.CancelAsync();
            try
            {
                await _consumerLoop;
            }
            catch (OperationCanceledException)
            {
            }
            _cts.Dispose();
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
