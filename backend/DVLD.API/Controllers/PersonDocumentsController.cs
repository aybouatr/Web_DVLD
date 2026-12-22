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
[Route("api/people/{personId:int:min(1)}/documents")]
[Authorize(Roles = nameof(StaffRole.Admin) + "," + nameof(StaffRole.Employee))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class PersonDocumentsController(IPersonDocumentService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<PersonDocumentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<PersonDocumentResponse>>> GetByPersonId(
        int personId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.GetByPersonIdAsync(
                personId,
                GetActingUserId(),
                cancellationToken));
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

    [HttpGet("/api/person-documents/{id:int:min(1)}")]
    [ProducesResponseType(typeof(PersonDocumentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PersonDocumentResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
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
    [ProducesResponseType(typeof(PersonDocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PersonDocumentResponse>> Create(
        int personId,
        [FromBody] PersonDocumentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var document = await service.CreateAsync(
                personId,
                request,
                GetActingUserId(),
                cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return BadRequest();
        }
        catch (Exception exception) when (
            exception is ConflictException
                or DbUpdateConcurrencyException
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
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPatch("/api/person-documents/{id:int:min(1)}/review")]
    [ProducesResponseType(typeof(PersonDocumentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PersonDocumentResponse>> Review(
        int id,
        [FromBody] PersonDocumentReviewRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.ReviewAsync(id, request, GetActingUserId(), cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return BadRequest();
        }
        catch (ConflictException)
        {
            return Conflict();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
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

    private int GetActingUserId() =>
        int.Parse(User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
}
