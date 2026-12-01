using MasterProgulov.Contracts.History;
using MasterProgulov.Core.Models;
using MasterProgulov.HistoryService.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace MasterProgulov.HistoryService.Controllers;

[ApiController]
[Route("api/history")]
public sealed class HistoryController : ControllerBase
{
    private readonly IHistoryRepository _repository;
    private readonly ILogger<HistoryController> _logger;

    public HistoryController(
        IHistoryRepository repository,
        ILogger<HistoryController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [HttpPost("records")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Record([FromBody] RecordAskedRequest request)
    {
        if (request.DayNumber <= 0)
        {
            return BadRequest("DayNumber должен быть >= 1.");
        }

        _repository.Record(request.SessionId, request.DayNumber, request.Subject, request.WasAsked);

        _logger.LogDebug(
            "Записано в историю: session={SessionId}, day={Day}, subject={Subject}, asked={WasAsked}",
            request.SessionId,
            request.DayNumber,
            request.Subject,
            request.WasAsked);

        return NoContent();
    }

    [HttpGet("sessions/{sessionId:guid}/subjects/{subject}/yesterday")]
    [ProducesResponseType(typeof(YesterdayAskedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<YesterdayAskedResponse> GetYesterday(
        [FromRoute] Guid sessionId,
        [FromRoute] Subject subject,
        [FromQuery] int day)
    {
        if (day <= 0)
        {
            return BadRequest("Параметр day должен быть >= 1.");
        }
        
        if (day == 1)
        {
            return Ok(new YesterdayAskedResponse(sessionId, 0, subject, WasAsked: false));
        }

        var yesterday = day - 1;
        if (!_repository.TryGet(sessionId, yesterday, subject, out var wasAsked))
        {
            return NotFound($"Запись за день {yesterday} по предмету {subject} для сессии {sessionId} не найдена.");
        }

        return Ok(new YesterdayAskedResponse(sessionId, yesterday, subject, wasAsked));
    }

    [HttpGet("sessions/{sessionId:guid}/days/{day:int}")]
    [ProducesResponseType(typeof(IReadOnlyDictionary<Subject, bool>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyDictionary<Subject, bool>> GetDay(
        [FromRoute] Guid sessionId,
        [FromRoute] int day)
    {
        return Ok(_repository.GetDay(sessionId, day));
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult ClearSession([FromRoute] Guid sessionId)
    {
        _repository.ClearSession(sessionId);
        return NoContent();
    }
}
