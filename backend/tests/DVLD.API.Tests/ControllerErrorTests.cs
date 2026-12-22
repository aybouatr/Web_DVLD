using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using DVLD.API.Controllers;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DVLD.API.Tests;

public class ControllerErrorTests
{
    private static readonly Type[] Controllers =
    {
        typeof(AuthController), typeof(PeopleController), typeof(UsersController),
        typeof(ApplicationsController), typeof(ApplicationTypesController),
        typeof(LocalLicenseApplicationsController), typeof(LicensesController),
        typeof(DriversController),
        typeof(ActivityHistoryController),
        typeof(PersonDocumentsController),
        typeof(DetentionsController), typeof(InternationalLicensesController),
        typeof(TestTypesController), typeof(TestAppointmentsController),
        typeof(TestsController), typeof(LicenseClassesController)
    };

    public static IEnumerable<object[]> EndpointErrors()
    {
        foreach (var controller in Controllers)
        {
            foreach (var action in controller.GetMethods()
                         .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any()))
            {
                yield return new object[] { controller.Name, action.Name, "unexpected", 500 };
                yield return new object[] { controller.Name, action.Name, "uncancelled-operation", 500 };

                if (action.Name is "GetById" or "Me" or "Update" or "Delete"
                    or "UpdateFees" or "UpdateClassFee" or "Release" or "Cancel" or "Record"
                    or "CreateRenewalApplication" or "IssueRenewal" or "Replace")
                {
                    yield return new object[] { controller.Name, action.Name, "not-found", 404 };
                }
                if (action.Name is "Create" or "Update" or "Register" or "Login" or "Refresh" or "Logout"
                    or "Detain" or "Issue" or "Record" or "UpdateFees" or "UpdateClassFee" or "UpdateSettings"
                    or "CreateRenewalApplication" or "Replace")
                {
                    yield return new object[] { controller.Name, action.Name, "business-rule", 400 };
                    yield return new object[] { controller.Name, action.Name, "validation", 400 };
                }
                if (action.Name is "Create" or "Update" or "Register" or "Delete"
                    or "Detain" or "Release" or "Issue" or "Record" or "CreateRenewalApplication"
                    or "IssueRenewal" or "Replace"
                    || action.Name == "Cancel" && controller == typeof(InternationalLicensesController))
                {
                    yield return new object[] { controller.Name, action.Name, "conflict", 409 };
                    yield return new object[] { controller.Name, action.Name, "concurrency", 409 };
                }
                if (action.Name is "Create" or "Update" or "Register" or "Delete"
                    or "Detain" or "Release" or "Issue" or "Record" or "CreateRenewalApplication"
                    or "Replace")
                {
                    yield return new object[] { controller.Name, action.Name, "foreign-key", action.Name == "Delete" ? 409 : 400 };
                }
                if (action.Name is "Create" or "Update" or "Register" or "Detain" or "Issue" or "Record"
                    or "CreateRenewalApplication" or "Replace" or "IssueRenewal")
                {
                    yield return new object[] { controller.Name, action.Name, "unique", 409 };
                    yield return new object[] { controller.Name, action.Name, "database-failure", 500 };
                }
                if (controller == typeof(AuthController) && action.Name is "Login" or "Refresh" or "Me")
                {
                    yield return new object[] { controller.Name, action.Name, "authentication", 401 };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(EndpointErrors))]
    public async Task EachEndpoint_ReturnsExpectedErrorStatus(string controller, string action, string error, int status)
    {
        Exception exception = error switch
        {
            "not-found" => new NotFoundException("Record was not found."),
            "business-rule" => new BusinessRuleException("Invalid request data."),
            "validation" => new ValidationException("Invalid fields."),
            "conflict" => new ConflictException("Record already exists."),
            "authentication" => new AuthenticationException("Invalid credentials."),
            "concurrency" => new DbUpdateConcurrencyException(),
            "foreign-key" => DatabaseError(PostgresErrorCodes.ForeignKeyViolation),
            "unique" => DatabaseError(PostgresErrorCodes.UniqueViolation),
            "database-failure" => new DbUpdateException("Sensitive database details."),
            "uncancelled-operation" => new OperationCanceledException("Sensitive internal timeout details."),
            _ => new InvalidOperationException("Sensitive internal details.")
        };

        var (result, challenge) = await InvokeAsync(controller, action, exception);
        if (status == StatusCodes.Status500InternalServerError
            || controller is nameof(ApplicationTypesController)
                or nameof(LocalLicenseApplicationsController)
                or nameof(LicensesController)
                or nameof(DriversController)
                or nameof(PersonDocumentsController)
                or nameof(DetentionsController)
                or nameof(InternationalLicensesController)
                or nameof(TestTypesController)
                or nameof(TestAppointmentsController)
                or nameof(TestsController)
                or nameof(LicenseClassesController))
        {
            var statusResult = Assert.IsAssignableFrom<StatusCodeResult>(result);
            Assert.Equal(status, statusResult.StatusCode);
            return;
        }

        var response = Assert.IsType<ObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(response.Value);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(status, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Title));
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        Assert.DoesNotContain("Sensitive", JsonSerializer.Serialize(problem));
        if (status == 401)
        {
            Assert.Equal("Bearer", challenge);
        }
    }

    [Theory]
    [InlineData("PeopleController", "Create", "IX_People_NationalNo", "A person with this national number already exists.")]
    [InlineData("PeopleController", "Update", "IX_People_NationalNo", "A person with this national number already exists.")]
    [InlineData("UsersController", "Create", "IX_Users_UserName", "A user with this username already exists.")]
    [InlineData("UsersController", "Update", "IX_Users_PersonID", "The selected person already has a user account.")]
    [InlineData("AuthController", "Register", "IX_People_NationalNo", "A person with this national number already exists.")]
    [InlineData("AuthController", "Register", "IX_Users_UserName", "A user with this username already exists.")]
    [InlineData("AuthController", "Register", "IX_Users_PersonID", "The selected person already has a user account.")]
    public async Task UniqueConstraints_ReturnSpecificConflictMessage(string controller, string action,
        string constraint, string detail)
    {
        var (result, _) = await InvokeAsync(controller, action, DatabaseError(PostgresErrorCodes.UniqueViolation, constraint));

        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(409, response.StatusCode);
        Assert.Equal(detail, Assert.IsType<ProblemDetails>(response.Value).Detail);
    }

    public static IEnumerable<object[]> Endpoints() => Controllers.SelectMany(controller => controller.GetMethods()
        .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any())
        .Select(method => new object[] { controller.Name, method.Name }));

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task CancelledRequest_IsNotConvertedToServerError(string controller, string action)
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => InvokeAsync(controller, action,
            new OperationCanceledException(cancellation.Token), cancellation.Token));
    }

    private static DbUpdateException DatabaseError(string sqlState, string? constraint = null) =>
        new("Sensitive SQL details.", new PostgresException("Sensitive database details.",
            "ERROR", "ERROR", sqlState, constraintName: constraint));

    private static async Task<(IActionResult Result, string Challenge)> InvokeAsync(string controllerName,
        string actionName, Exception exception, CancellationToken cancellationToken = default)
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(FailingService<IAuthService>(exception))
            .AddSingleton(FailingService<IActivityHistoryService>(exception))
            .AddSingleton(FailingService<IUserService>(exception))
            .AddSingleton(FailingService<IPersonService>(exception))
            .AddSingleton(FailingService<IPersonDocumentService>(exception))
            .AddSingleton(FailingService<IApplicationService>(exception))
            .AddSingleton(FailingService<IApplicationTypeService>(exception))
            .AddSingleton(FailingService<ILocalLicenseApplicationService>(exception))
            .AddSingleton(FailingService<ILicenseService>(exception))
            .AddSingleton(FailingService<IDriverService>(exception))
            .AddSingleton(FailingService<IDetentionService>(exception))
            .AddSingleton(FailingService<IInternationalLicenseService>(exception))
            .AddSingleton(FailingService<ITestTypeService>(exception))
            .AddSingleton(FailingService<ITestAppointmentService>(exception))
            .AddSingleton(FailingService<ITestService>(exception))
            .AddSingleton(FailingService<ILicenseClassService>(exception))
            .AddControllers().Services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "1") }, "Test"));
        var controllerType = Controllers.Single(type => type.Name == controllerName);
        var controller = (ControllerBase)ActivatorUtilities.CreateInstance(services, controllerType);
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        var action = controllerType.GetMethod(actionName)!;
        var arguments = action.GetParameters().Select(parameter => parameter.ParameterType switch
        {
            var type when type == typeof(CancellationToken) => (object)cancellationToken,
            var type when type == typeof(int) => 1,
            var type when type == typeof(string) => string.Empty,
            var type => Activator.CreateInstance(type)
        }).ToArray();

        var task = (Task)action.Invoke(controller, arguments)!;
        await task;
        var response = task.GetType().GetProperty("Result")!.GetValue(task)!;
        var result = response as IActionResult ?? (IActionResult)response.GetType().GetProperty("Result")!.GetValue(response)!;
        return (result, context.Response.Headers.WWWAuthenticate.ToString());
    }

    private static T FailingService<T>(Exception exception) where T : class
    {
        var service = DispatchProxy.Create<T, FailingServiceProxy>();
        ((FailingServiceProxy)(object)service).Exception = exception;
        return service;
    }
}

public class FailingServiceProxy : DispatchProxy
{
    public Exception Exception { get; set; } = null!;

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method!.ReturnType == typeof(Task))
        {
            return Task.FromException(Exception);
        }
        var resultType = method.ReturnType.GetGenericArguments().Single();
        return typeof(Task).GetMethods()
            .Single(candidate => candidate.Name == nameof(Task.FromException) && candidate.IsGenericMethodDefinition)
            .MakeGenericMethod(resultType).Invoke(null, new object[] { Exception });
    }
}
