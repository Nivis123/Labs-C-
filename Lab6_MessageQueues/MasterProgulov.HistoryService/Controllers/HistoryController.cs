using MasterProgulov.Contracts.History;
using MasterProgulov.Core.Models;
using MasterProgulov.HistoryService.Abstractions;
using MasterProgulov.HistoryService.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MasterProgulov.HistoryService.Controllers;

[ApiController]
[Route("api/history")]
public sealed class HistoryController : ControllerBase
{
    private readonly IHistoryBarrierStore _store;
    private readonly HistoryServiceOptions _options;
    private readonly ILogger<HistoryController> _logger;

    public HistoryController(
        IHistoryBarrierStore store,
        IOptions<HistoryServiceOptions> options,
        ILogger<HistoryController> logger)
    {
        _store = store;
        _options = options.Value;
        _logger = logger;
    }
    
    [HttpGet("sessions/{sessionId:guid}/subjects/{subject}/yesterday")]
    [ProducesResponseType(typeof(YesterdayAskedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<YesterdayAskedResponse>> GetYesterday(
        [FromRoute] Guid sessionId,
        [FromRoute] Subject subject,
        [FromQuery] int day,
        CancellationToken cancellationToken)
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
        var timeout = TimeSpan.FromSeconds(Math.Max(1, _options.WaitTimeoutSeconds));

        try
        {
            var wasAsked = await _store.WaitAndGetAsync(sessionId, yesterday, subject, timeout, cancellationToken);
            return Ok(new YesterdayAskedResponse(sessionId, yesterday, subject, wasAsked));
        }
        catch (TimeoutException)
        {
            _logger.LogWarning(
                "Таймаут ({TimeoutSec}s) ожидания записи из очереди: session={SessionId}, day={Day}, subject={Subject}",
                timeout.TotalSeconds,
                sessionId,
                yesterday,
                subject);

            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                $"Данные за день {yesterday} по предмету {subject} не поступили из очереди за {timeout.TotalSeconds:F0} сек.");
        }
    }

    [HttpGet("sessions/{sessionId:guid}/days/{day:int}")]
    [ProducesResponseType(typeof(IReadOnlyDictionary<Subject, bool>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyDictionary<Subject, bool>> GetDay(
        [FromRoute] Guid sessionId,
        [FromRoute] int day)
    {
        return Ok(_store.GetCompletedDay(sessionId, day));
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult ClearSession([FromRoute] Guid sessionId)
    {
        _store.ClearSession(sessionId);
        return NoContent();
    }
}
