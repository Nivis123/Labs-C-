using MasterProgulov.Contracts.Teacher;
using MasterProgulov.TeacherService.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace MasterProgulov.TeacherService.Controllers;

[ApiController]
[Route("api/lesson")]
public sealed class LessonController : ControllerBase
{
    private readonly ILessonProcessor _lessonProcessor;
    private readonly ITeacherRuleProvider _ruleProvider;

    public LessonController(
        ILessonProcessor lessonProcessor,
        ITeacherRuleProvider ruleProvider)
    {
        _lessonProcessor = lessonProcessor;
        _ruleProvider = ruleProvider;
    }

    [HttpGet("info")]
    [ProducesResponseType(typeof(TeacherInfoResponse), StatusCodes.Status200OK)]
    public ActionResult<TeacherInfoResponse> GetInfo()
    {
        return Ok(new TeacherInfoResponse(_ruleProvider.Subject));
    }

    [HttpPost("attend")]
    [ProducesResponseType(typeof(LessonAttendResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LessonAttendResponse>> Attend(
        [FromBody] LessonAttendRequest request,
        CancellationToken cancellationToken)
    {
        if (request.DayNumber <= 0)
        {
            return BadRequest("DayNumber должен быть >= 1.");
        }

        var response = await _lessonProcessor.ProcessLessonAsync(request, cancellationToken);
        return Ok(response);
    }
}
