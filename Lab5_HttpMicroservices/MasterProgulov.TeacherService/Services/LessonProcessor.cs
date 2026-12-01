using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;
using MasterProgulov.TeacherService.Abstractions;

namespace MasterProgulov.TeacherService.Services;

public sealed class LessonProcessor : ILessonProcessor
{
    private readonly ITeacherRuleProvider _ruleProvider;
    private readonly IHistoryClient _historyClient;
    private readonly IRandomSource _random;
    private readonly ILogger<LessonProcessor> _logger;

    public LessonProcessor(
        ITeacherRuleProvider ruleProvider,
        IHistoryClient historyClient,
        IRandomSource random,
        ILogger<LessonProcessor> logger)
    {
        _ruleProvider = ruleProvider;
        _historyClient = historyClient;
        _random = random;
        _logger = logger;
    }

    public async Task<LessonAttendResponse> ProcessLessonAsync(
        LessonAttendRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.DayNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "DayNumber должен быть >= 1.");
        }

        var subject = _ruleProvider.Subject;
        var rule = _ruleProvider.GetOrCreateRule(request.SessionId);
        var yesterday = await LoadRequiredYesterdayHistoryAsync(request.SessionId, request.DayNumber, rule, cancellationToken);

        var wasAsked = rule.ShouldAsk(yesterday, _random);
        
        await _historyClient.RecordAskedAsync(
            request.SessionId,
            request.DayNumber,
            subject,
            wasAsked,
            cancellationToken);

        var eliminated = !request.StudentAttended && wasAsked;

        _logger.LogDebug(
            "День {Day} [{Subject}]: attended={Attended}, asked={Asked}, eliminated={Eliminated}",
            request.DayNumber,
            subject,
            request.StudentAttended,
            wasAsked,
            eliminated);

        return new LessonAttendResponse(
            SessionId: request.SessionId,
            DayNumber: request.DayNumber,
            Subject: subject,
            StudentAttended: request.StudentAttended,
            WasAsked: wasAsked,
            Eliminated: eliminated);
    }

    private async Task<IReadOnlyDictionary<Subject, bool>> LoadRequiredYesterdayHistoryAsync(
        Guid sessionId,
        int currentDay,
        TeacherRule rule,
        CancellationToken cancellationToken)
    {
        var yesterday = new Dictionary<Subject, bool>();

        if (currentDay <= 1 || rule.Kind == TeacherRuleKind.RandomHalf)
        {
            return yesterday;
        }

        if (rule.Kind == TeacherRuleKind.AskedYesterdayForSubject)
        {
            yesterday[rule.SubjectA] = await _historyClient.WasAskedYesterdayAsync(
                sessionId,
                rule.SubjectA,
                currentDay,
                cancellationToken);
            return yesterday;
        }

        if (rule.Kind == TeacherRuleKind.ExclusiveOrYesterdaySubjects)
        {
            var taskA = _historyClient.WasAskedYesterdayAsync(sessionId, rule.SubjectA, currentDay, cancellationToken);
            var taskB = _historyClient.WasAskedYesterdayAsync(sessionId, rule.SubjectB, currentDay, cancellationToken);
            await Task.WhenAll(taskA, taskB);

            yesterday[rule.SubjectA] = await taskA;
            yesterday[rule.SubjectB] = await taskB;
        }

        return yesterday;
    }
}
