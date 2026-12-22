using System.Globalization;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DVLD.API.Controllers;

[ApiController]
[Route("api/activity-history")]
[Authorize(Roles = nameof(StaffRole.Admin))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class ActivityHistoryController(IActivityHistoryService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<ActivityLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<ActivityLogResponse>>> GetAll(
        [FromQuery] int? userId,
        [FromQuery] string? action,
        [FromQuery] int? recordId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.GetAllAsync(
                userId,
                action,
                recordId,
                from,
                to,
                GetActingUserId(),
                cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (BusinessRuleException)
        {
            return BadRequest();
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    private int GetActingUserId() =>
        int.Parse(User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
}
