using Microsoft.AspNetCore.Mvc;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.UseCases;

namespace TimesheetCandidateTask.Api.Controllers;

[ApiController]
[Route("api/timesheets")]
public sealed class TimesheetsController : ControllerBase
{
    private readonly ITimesheetService _service;

    public TimesheetsController(ITimesheetService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(TimesheetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public Task<ActionResult<TimesheetResponse>> Get(Guid retailId, DateTime periodStart, CancellationToken cancellationToken) =>
        RespondAsync(async () => await _service.GetAsync(retailId, periodStart, cancellationToken)
            ?? throw new KeyNotFoundException("Табель за указанный месяц не найден."));

    [HttpPut]
    [ProducesResponseType(typeof(TimesheetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public Task<ActionResult<TimesheetResponse>> Save(SaveTimesheetRequest request, CancellationToken cancellationToken) =>
        RespondAsync(() => _service.SaveAsync(request, cancellationToken));

    [HttpPost("{retailId:guid}/{periodStart:datetime}/lines")]
    [ProducesResponseType(typeof(TimesheetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public Task<ActionResult<TimesheetResponse>> AddLine(Guid retailId, DateTime periodStart, AddTimesheetLineRequest request, CancellationToken cancellationToken) =>
        RespondAsync(() => _service.AddLineAsync(retailId, periodStart, request, cancellationToken));

    [HttpPut("{retailId:guid}/{periodStart:datetime}/lines/{lineId:int}/comment")]
    [ProducesResponseType(typeof(TimesheetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public Task<ActionResult<TimesheetResponse>> UpdateComment(Guid retailId, DateTime periodStart, int lineId, UpdateDayCommentRequest request, CancellationToken cancellationToken) =>
        RespondAsync(() => _service.UpdateDayCommentAsync(retailId, periodStart, lineId, request, cancellationToken));

    private async Task<ActionResult<TimesheetResponse>> RespondAsync(Func<Task<TimesheetResponse>> operation)
    {
        try
        {
            return Ok(await operation());
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ErrorResponse(exception.Message));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ErrorResponse(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ErrorResponse(exception.Message));
        }
    }
}
