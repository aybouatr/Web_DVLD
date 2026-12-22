using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class TestService : ITestService
{
    private readonly ITestRepository _repository;
    private readonly TimeProvider _timeProvider;

    public TestService(ITestRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<TestResponse>> GetAllAsync(
        int? testId,
        int? appointmentId,
        int? testTypeId,
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var tests = await _repository.GetAllAsync(
            testId,
            appointmentId,
            testTypeId,
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            cancellationToken);
        await RecordActivityAsync("Tests.List", null, actingUserId, cancellationToken);
        return tests.Select(ToResponse).ToList();
    }

    public async Task<TestResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var test = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Test {id} was not found.");
        await RecordActivityAsync("Tests.View", id, actingUserId, cancellationToken);
        return ToResponse(test);
    }

    public async Task<TestResponse> RecordAsync(
        TestRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _repository.GetAppointmentAsync(
                request.TestAppointmentId,
                cancellationToken)
            ?? throw new NotFoundException($"Test appointment {request.TestAppointmentId} was not found.");
        if (appointment.IsLocked || appointment.Tests.Count != 0)
        {
            throw new ConflictException("A result has already been recorded for this appointment.");
        }

        var appointmentDate = DateTime.SpecifyKind(appointment.AppointmentDate, DateTimeKind.Utc);
        if (appointmentDate > _timeProvider.GetUtcNow().UtcDateTime)
        {
            throw new ConflictException("The test result cannot be recorded before its appointment.");
        }

        var application = appointment.Application;
        if (application.Status != ApplicationStatus.New
            || application.ApplicationTypeId is not (1 or 2)
            || application.ApplicationTypeId == 2 && appointment.TestTypeId != 1)
        {
            throw new ConflictException("The application is no longer open for test results.");
        }

        if (appointment.TestTypeId == 2 && request.Score is null)
        {
            throw new BusinessRuleException("A theory-test score from 0 to 100 is required.");
        }

        if (appointment.TestTypeId != 2 && request.Score is not null)
        {
            throw new BusinessRuleException("Scores are only recorded for theory tests.");
        }

        for (var prerequisiteTypeId = 1; prerequisiteTypeId < appointment.TestTypeId; prerequisiteTypeId++)
        {
            var prerequisite = await _repository.GetLatestTestAsync(
                application.Id,
                prerequisiteTypeId,
                cancellationToken);
            if (prerequisite is null
                || !prerequisite.Result
                || prerequisite.TestAppointment.AppointmentDate > appointment.AppointmentDate)
            {
                throw new ConflictException(
                    "All earlier tests must be passed and scheduled no later than this test.");
            }
        }

        var test = new Test
        {
            TestAppointmentId = appointment.Id,
            TestAppointment = appointment,
            Result = request.Result
                ?? throw new BusinessRuleException("The pass/fail result is required."),
            Score = request.Score,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedByUserId = actingUserId
        };
        appointment.IsLocked = true;
        if (appointment.RetakeTestApplication is { Status: ApplicationStatus.New } retakeApplication)
        {
            var now = ToDatabaseTimestamp(_timeProvider.GetUtcNow());
            retakeApplication.Status = ApplicationStatus.Completed;
            retakeApplication.LastStatusDate = now;
        }

        _repository.AddTest(test);
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("Tests.Record", null, actingUserId),
            () => test.Id,
            cancellationToken);
        return ToResponse(test);
    }

    private async Task RecordActivityAsync(
        string action,
        int? recordId,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        _repository.AddActivity(CreateActivity(action, recordId, actingUserId));
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private ActivityLog CreateActivity(string action, int? recordId, int actingUserId) => new()
    {
        UserId = actingUserId,
        Action = action,
        RecordId = recordId,
        OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
    };

    private static DateTime ToDatabaseTimestamp(DateTimeOffset value)
    {
        var utc = value.UtcDateTime;
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, utc.Second,
            DateTimeKind.Unspecified);
    }

    private static DateTimeOffset ToUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static TestResponse ToResponse(Test test)
    {
        var appointment = test.TestAppointment;
        var person = appointment.Application.ApplicantPerson;
        return new TestResponse
        {
            Id = test.Id,
            TestAppointmentId = appointment.Id,
            ApplicationNumber = appointment.ApplicationId,
            TestTypeId = appointment.TestTypeId,
            TestTypeTitle = appointment.TestType.Title,
            ApplicantNationalNo = person.NationalNO,
            ApplicantName = person.FullName(),
            AppointmentDate = ToUtc(appointment.AppointmentDate),
            Result = test.Result,
            Score = test.Score,
            Notes = test.Notes,
            CreatedByUserId = test.CreatedByUserId
        };
    }
}