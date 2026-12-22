using System.ComponentModel.DataAnnotations;
using System.Globalization;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Npgsql;

namespace DVLD.API.Controllers;

[ApiController]
[Route("api/people")]
[Authorize(Roles = nameof(StaffRole.Admin) + "," + nameof(StaffRole.Employee))]
public class PeopleController : ControllerBase
{
    private readonly IPersonService _personService;

    public PeopleController(IPersonService personService)
    {
        _personService = personService;
    }



    [HttpGet]
    [ProducesResponseType(typeof(List<PersonResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<PersonResponse>>> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _personService.GetAllAsync(GetActingUserId(), cancellationToken));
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
    [ProducesResponseType(typeof(PersonResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PersonResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _personService.GetByIdAsync(id, GetActingUserId(), cancellationToken));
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
    [ProducesResponseType(typeof(PersonResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PersonResponse>> Create(
        PersonRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var person = await _personService.CreateAsync(request, GetActingUserId(), cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = person.Id }, person);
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
        { SqlState: PostgresErrorCodes.UniqueViolation } databaseException)
        {
            var detail = databaseException.ConstraintName switch
            {
                "IX_People_NationalNo" => "A person with this national number already exists.",
                _ => "A record with the same unique value already exists."
            };
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: detail);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid nationality",
                detail: "The selected nationality country no longer exists.");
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
    public async Task<IActionResult> Update(
        int id,
        PersonRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _personService.UpdateAsync(id, request, GetActingUserId(), cancellationToken);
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
        { SqlState: PostgresErrorCodes.UniqueViolation } databaseException)
        {
            var detail = databaseException.ConstraintName switch
            {
                "IX_People_NationalNo" => "A person with this national number already exists.",
                _ => "A record with the same unique value already exists."
            };
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: detail);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid nationality",
                detail: "The selected nationality country no longer exists.");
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
            await _personService.DeleteAsync(id, GetActingUserId(), cancellationToken);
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
