using System.ComponentModel.DataAnnotations;
using System.Globalization;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DVLD.API.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUserService _userService;

    public AuthController(IAuthService authService, IUserService userService)
    {
        _authService = authService;
        _userService = userService; 
    }

    [AllowAnonymous] 
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _authService.LoginAsync(request, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (AuthenticationException exception)
        {
            Response.Headers.WWWAuthenticate = "Bearer";
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication failed",
                detail: exception.Message);
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request data",
                detail: exception.Message);
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [AllowAnonymous] 
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshTokenRequest request,
        CancellationToken cancellationToken) 
    {
        try
        {
            return Ok(await _authService.RefreshAsync(request, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (AuthenticationException exception)
        {
            Response.Headers.WWWAuthenticate = "Bearer";
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication failed",
                detail: exception.Message);
        }
        catch (Exception exception) when (exception is BusinessRuleException or ValidationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request data",
                detail: exception.Message);
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _authService.LogoutAsync(request, cancellationToken);
            return NoContent();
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
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _userService.RegisterAsync(request, cancellationToken);
            return CreatedAtAction(nameof(UsersController.GetById), "Users", new { id = user.Id }, user);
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
                "IX_Users_UserName" => "A user with this username already exists.",
                "IX_Users_PersonID" => "The selected person already has a user account.",
                _ => "A record with the same unique value already exists."
            };
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: detail);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            var detail = exception.Entries.Any(entry => entry.Entity is Person)
                ? "The selected nationality country no longer exists."
                : "The selected person no longer exists.";
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid reference",
                detail: detail);
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
            return Ok(await _userService.GetByIdAsync(userId, userId, cancellationToken));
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
        catch (AuthenticationException exception)
        {
            Response.Headers.WWWAuthenticate = "Bearer";
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication failed",
                detail: exception.Message);
        }
        catch
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }
}
