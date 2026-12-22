using System.ComponentModel.DataAnnotations;
using System.Globalization;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DVLD.API.Controllers;

[ApiController]
[Route("api/tests")]
[Authorize(Roles = nameof(StaffRole.Admin) + "," + nameof(StaffRole.Employee))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class TestsController(ITestService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<TestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<TestResponse>>> GetAll(
        [FromQuery] int? testId,
        [FromQuery] int? appointmentId,
        [FromQuery] int? testTypeId,
        [FromQuery] string? nationalNo,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.GetAllAsync(
                testId,
                appointmentId,
                testTypeId,
                nationalNo,
                GetActingUserId(),
                cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpGet("{id:int:min(1)}")]
    [ProducesResponseType(typeof(TestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TestResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.GetByIdAsync(id, GetActingUserId(), cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPost]
    [ProducesResponseType(typeof(TestResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TestResponse>> Record(
        [FromBody] TestRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var test = await service.RecordAsync(request, GetActingUserId(), cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = test.Id }, test);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return BadRequest();
        }
        catch (ConflictException)
        {
            return Conflict();
        }
        catch (Exception exception) when (
            exception is DbUpdateConcurrencyException
                or DbUpdateException
                {
                    InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                })
        {
            return Conflict();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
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