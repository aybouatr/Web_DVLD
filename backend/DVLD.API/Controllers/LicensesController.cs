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
[Route("api/licenses")]
[Authorize(Roles = nameof(StaffRole.Admin) + "," + nameof(StaffRole.Employee))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class LicensesController : ControllerBase
{
    private readonly ILicenseService _licenseService;

    public LicensesController(ILicenseService licenseService)
    {
        _licenseService = licenseService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<LicenseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<LicenseResponse>>> GetAll(
        [FromQuery] int? licenseNumber,
        [FromQuery] string? nationalNo,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            return Ok(await _licenseService.GetAllAsync(
                licenseNumber,
                nationalNo,
                userId,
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

    [HttpGet("{licenseNumber:int:min(1)}")]
    [ProducesResponseType(typeof(LicenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LicenseResponse>> GetByLicenseNumber(
        int licenseNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            return Ok(await _licenseService.GetByLicenseNumberAsync(
                licenseNumber,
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

    [HttpPost("issue/{applicationNumber:int:min(1)}")]
    [ProducesResponseType(typeof(LicenseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LicenseResponse>> Issue(
        int applicationNumber,
        [FromBody] IssueLicenseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetActingUserId();
            var license = await _licenseService.IssueAsync(
                applicationNumber,
                request,
                userId,
                cancellationToken);
            return CreatedAtAction(
                nameof(GetByLicenseNumber),
                new { licenseNumber = license.LicenseNumber },
                license);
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

    [HttpPost("{licenseNumber:int:min(1)}/renewal-applications")]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApplicationResponse>> CreateRenewalApplication(
        int licenseNumber,
        [FromBody] RenewLicenseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var application = await _licenseService.CreateRenewalApplicationAsync(
                licenseNumber,
                request,
                GetActingUserId(),
                cancellationToken);
            return Created($"/api/applications/{application.Id}", application);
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

    [HttpPost("renewals/{applicationNumber:int:min(1)}/issue")]
    [ProducesResponseType(typeof(LicenseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LicenseResponse>> IssueRenewal(
        int applicationNumber,
        [FromBody] IssueLicenseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var license = await _licenseService.IssueRenewalAsync(
                applicationNumber,
                request,
                GetActingUserId(),
                cancellationToken);
            return CreatedAtAction(
                nameof(GetByLicenseNumber),
                new { licenseNumber = license.LicenseNumber },
                license);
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
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict();
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPost("{licenseNumber:int:min(1)}/replacement")]
    [ProducesResponseType(typeof(LicenseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LicenseResponse>> Replace(
        int licenseNumber,
        [FromBody] ReplaceLicenseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var license = await _licenseService.ReplaceAsync(
                licenseNumber,
                request,
                GetActingUserId(),
                cancellationToken);
            return CreatedAtAction(
                nameof(GetByLicenseNumber),
                new { licenseNumber = license.LicenseNumber },
                license);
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

    private int GetActingUserId() =>
        int.Parse(User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
}