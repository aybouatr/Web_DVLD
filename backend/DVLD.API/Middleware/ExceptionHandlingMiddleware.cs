using System.ComponentModel.DataAnnotations;
using DVLD.Business.Exceptions;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DVLD.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Abort();
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var (statusCode, title, detail) = DescribeError(exception);

            if (statusCode == StatusCodes.Status401Unauthorized)
            {
                context.Response.Headers.WWWAuthenticate = "Bearer";
            }

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "An unexpected error occurred while processing the request.");
            }

            await Results.Problem(
                statusCode: statusCode,
                title: title,
                detail: detail,
                instance: context.Request.Path,
                extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier })
                .ExecuteAsync(context);
        }
    }

    private static (int StatusCode, string Title, string Detail) DescribeError(Exception exception)
    {
        return exception switch
        {
            AuthenticationException => (401, "Authentication failed", exception.Message),
            NotFoundException => (404, "Record not found", exception.Message),
            ConflictException => (409, "Conflict", exception.Message),
            BusinessRuleException or ValidationException => (400, "Invalid request data", exception.Message),
            DbUpdateConcurrencyException =>
                (409, "Conflict", "The record was changed or deleted by another request. Reload and try again."),
            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_People_NationalNo"
                }
            } => (409, "Conflict", "A person with this national number already exists."),
            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_Users_UserName"
                }
            } => (409, "Conflict", "A user with this username already exists."),
            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_Users_PersonID"
                }
            } => (409, "Conflict", "The selected person already has a user account."),
            DbUpdateException databaseException when
                databaseException.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.ForeignKeyViolation
                } => databaseException.Entries.Any(entry => entry.State == EntityState.Deleted)
                    ? (409, "Record is in use", "This record cannot be deleted because other records reference it.")
                    : databaseException.Entries.Any(entry => entry.Entity is Application)
                        ? (400, "Invalid application reference", "The selected applicant, application type, or creator user no longer exists.")
                    : databaseException.Entries.Any(entry => entry.Entity is User)
                        ? (400, "Invalid person", "The selected person no longer exists.")
                        : (400, "Invalid nationality", "The selected nationality country no longer exists."),
            _ => (500, "Server error", "An unexpected error occurred. Please try again later.")
        };
    }
}
