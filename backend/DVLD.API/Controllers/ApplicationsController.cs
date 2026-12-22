using System.ComponentModel.DataAnnotations;
using System.Globalization;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DVLD.API.Controllers;

[ApiController]
[Authorize(Roles = nameof(StaffRole.Admin) + "," + nameof(StaffRole.Employee))]
[Route("api/applications")] 
public class ApplicationsController : ControllerBase
{
    private readonly IApplicationService _applicationService;

    public ApplicationsController(IApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ApplicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<ApplicationResponse>>> GetAll(
        [FromQuery] int? applicationNumber,
        [FromQuery] string? nationalNo,
        [FromQuery] ApplicationStatus? status,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _applicationService.GetAllAsync(
                applicationNumber,
                nationalNo,
                status,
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
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApplicationResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _applicationService.GetByIdAsync(id, GetActingUserId(), cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Record not found",
                detail: exception.Message);
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApplicationResponse>> Create(ApplicationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var application = await _applicationService.CreateAsync(
                request,
                GetActingUserId(),
                cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = application.Id }, application);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request data",
                detail: exception.Message);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: "The record was changed or deleted by another request. Reload and try again.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: "A record with the same unique value already exists.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid application reference",
                detail: "The selected applicant, application type, or creator user no longer exists.");
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPut("{id:int:min(1)}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(int id, ApplicationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _applicationService.UpdateAsync(id, request, GetActingUserId(), cancellationToken);
            return NoContent();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Record not found",
                detail: exception.Message);
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request data",
                detail: exception.Message);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: "The record was changed or deleted by another request. Reload and try again.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: "A record with the same unique value already exists.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid application reference",
                detail: "The selected applicant, application type, or creator user no longer exists.");
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpDelete("{id:int:min(1)}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _applicationService.DeleteAsync(id, GetActingUserId(), cancellationToken);
            return NoContent();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Record not found",
                detail: exception.Message);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: "The record was changed or deleted by another request. Reload and try again.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Record is in use",
                detail: "This record cannot be deleted because other records reference it.");
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

    }

    private int GetActingUserId() =>
        int.Parse(User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
}
