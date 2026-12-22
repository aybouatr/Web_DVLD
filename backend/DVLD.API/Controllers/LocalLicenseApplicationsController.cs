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
[Route("api/local-license-applications")]
[Authorize(Roles = nameof(StaffRole.Admin) + "," + nameof(StaffRole.Employee))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class LocalLicenseApplicationsController : ControllerBase
{
    private readonly ILocalLicenseApplicationService _localLicenseApplicationService;

    public LocalLicenseApplicationsController(
        ILocalLicenseApplicationService localLicenseApplicationService)
    {
        _localLicenseApplicationService = localLicenseApplicationService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<LocalLicenseApplicationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<LocalLicenseApplicationResponse>>> GetAll(
        [FromQuery] int? applicationNumber,
        [FromQuery] string? nationalNo,
        [FromQuery] ApplicationStatus? status,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            return Ok(await _localLicenseApplicationService.GetAllAsync(
                applicationNumber,
                nationalNo,
                status,
                userId,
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

    [HttpGet("{applicationNumber:int:min(1)}")]
    [ProducesResponseType(typeof(LocalLicenseApplicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LocalLicenseApplicationResponse>> GetByApplicationNumber(
        int applicationNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            return Ok(await _localLicenseApplicationService.GetByApplicationNumberAsync(
                applicationNumber,
                userId,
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

    [HttpPost]
    [ProducesResponseType(typeof(LocalLicenseApplicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LocalLicenseApplicationResponse>> Create(
        [FromBody] LocalLicenseApplicationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            var application = await _localLicenseApplicationService.CreateAsync(
                request,
                userId,
                cancellationToken);
            return CreatedAtAction(
                nameof(GetByApplicationNumber),
                new { applicationNumber = application.ApplicationNumber },
                application);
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
                    InnerException: PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation
                    }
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

    [HttpPut("{applicationNumber:int:min(1)}")]
    [ProducesResponseType(typeof(LocalLicenseApplicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LocalLicenseApplicationResponse>> Update(
        int applicationNumber,
        [FromBody] LocalLicenseApplicationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            return Ok(await _localLicenseApplicationService.UpdateAsync(
                applicationNumber,
                request,
                userId,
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
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return BadRequest();
        }
        catch (Exception exception) when (
            exception is ConflictException
                or DbUpdateConcurrencyException
                or DbUpdateException
                {
                    InnerException: PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation
                    }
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

    [HttpPatch("{applicationNumber:int:min(1)}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Cancel(int applicationNumber, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            await _localLicenseApplicationService.CancelAsync(
                applicationNumber,
                userId,
                cancellationToken);
            return NoContent();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (ConflictException)
        {
            return Conflict();
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    private int GetActingUserId() =>
        int.Parse(User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
}