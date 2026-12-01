using System.Collections.Concurrent;
using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;
using MasterProgulov.Core.Services;
using MasterProgulov.TeacherService.Abstractions;
using MasterProgulov.TeacherService.Options;
using Microsoft.Extensions.Options;

namespace MasterProgulov.TeacherService.Services;

public sealed class TeacherRuleProvider : ITeacherRuleProvider
{
    private readonly TeacherServiceOptions _options;
    private readonly IRandomSource _random;
    private readonly ILogger<TeacherRuleProvider> _logger;
    private readonly ConcurrentDictionary<Guid, TeacherRule> _rulesBySession = new();

    public Subject Subject => _options.Subject;

    public TeacherRuleProvider(
        IOptions<TeacherServiceOptions> options,
        IRandomSource random,
        ILogger<TeacherRuleProvider> logger)
    {
        _options = options.Value;
        _random = random;
        _logger = logger;
    }

    public TeacherRule GetOrCreateRule(Guid sessionId)
    {
        return _rulesBySession.GetOrAdd(sessionId, sid =>
        {
            TeacherRule rule;
            if (_options.FixedRuleKind.HasValue)
            {
                var subjectA = _options.FixedSubjectA ?? Subject.Calculus;
                var subjectB = _options.FixedSubjectB ??
                               (subjectA == Subject.Calculus ? Subject.LinearAlgebra : Subject.Calculus);
                rule = new TeacherRule(_options.FixedRuleKind.Value, subjectA, subjectB);
            }
            else
            {
                rule = TeacherFactory.CreateRandomRule(_random);
            }

            _logger.LogInformation(
                "Преподаватель [{Subject}] сгенерировал скрытое правило для сессии {SessionId}: {Rule}",
                Subject,
                sid,
                rule);

            return rule;
        });
    }
}
