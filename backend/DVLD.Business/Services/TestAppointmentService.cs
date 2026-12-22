using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class TestAppointmentService : ITestAppointmentService
{
    private const int NewLocalLicenseApplicationTypeId = 1;
    private const int RetakeApplicationTypeId = 7;
    private readonly ITestAppointmentRepository _repository;
    private readonly ITestTypeRepository _testTypeRepository;
    private readonly TimeProvider _timeProvider;

    public TestAppointmentService(
        ITestAppointmentRepository repository,
        ITestTypeRepository testTypeRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _testTypeRepository = testTypeRepository;
        _timeProvider = timeProvider;
    }

    public async Task<List<TestAppointmentResponse>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        int? testTypeId,
        bool? isLocked,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var appointments = await _repository.GetAllAsync(
            applicationNumber,
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            testTypeId,
            isLocked,
            cancellationToken);
        await RecordActivityAsync("TestAppointments.List", null, actingUserId, cancellationToken);
        return appointments.Select(ToResponse).ToList();
    }

    public async Task<TestAppointmentResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await FindAsync(id, cancellationToken);
        await RecordActivityAsync("TestAppointments.View", id, actingUserId, cancellationToken);
        return ToResponse(appointment);
    }

    public async Task<TestAppointmentResponse> CreateAsync(
        TestAppointmentRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.TestTypeId is < 1 or > 3)
        {
            throw new BusinessRuleException("The selected test type is invalid.");
        }

        var application = await _repository.GetApplicationAsync(
                request.ApplicationNumber,
                cancellationToken)
            ?? throw new BusinessRuleException("The selected application does not exist.");
        var isInitialLicense = application.ApplicationTypeId == NewLocalLicenseApplicationTypeId;
        var isRenewal = application.ApplicationTypeId == 2;
        if (application.Status != ApplicationStatus.New
            || (!isInitialLicense && !isRenewal)
            || isInitialLicense && application.LocalDrivingLicenseApplication is null
            || isRenewal && (application.RelatedLicense is null || request.TestTypeId != 1))
        {
            throw new ConflictException("This application cannot be scheduled for the selected test.");
        }

        if (!await _repository.HasRequiredVerifiedDocumentsAsync(
                application.ApplicantPersonId,
                cancellationToken))
        {
            throw new ConflictException(
                "Verified identity and driving-training documents are required before scheduling tests.");
        }

        var now = _timeProvider.GetUtcNow();
        if (request.AppointmentDate <= now)
        {
            throw new BusinessRuleException("The appointment must be scheduled for a future date and time.");
        }

        var testType = await _testTypeRepository.GetByIdAsync(request.TestTypeId, cancellationToken)
            ?? throw new InvalidOperationException("The fixed test types have not been initialized.");
        var latestTest = await _repository.GetLatestTestAsync(
            application.Id,
            request.TestTypeId,
            cancellationToken);
        if (latestTest?.Result == true)
        {
            throw new ConflictException("This test has already been passed.");
        }

        if (latestTest is null && request.FailedTestId.HasValue)
        {
            throw new BusinessRuleException("A failed test ID can only be supplied when retaking a test.");
        }

        if (latestTest is { Result: false } && request.FailedTestId != latestTest.Id)
        {
            throw new ConflictException("Select the latest failed test when booking a retake.");
        }

        var requestedAppointmentDate = ToDatabaseTimestamp(request.AppointmentDate);
        for (var prerequisiteTypeId = 1; prerequisiteTypeId < request.TestTypeId; prerequisiteTypeId++)
        {
            var prerequisite = await _repository.GetLatestTestAsync(
                application.Id,
                prerequisiteTypeId,
                cancellationToken);
            if (prerequisite is null
                || !prerequisite.Result
                || prerequisite.TestAppointment.AppointmentDate > requestedAppointmentDate)
            {
                throw new ConflictException(
                    "All earlier tests must be passed and scheduled no later than this test.");
            }
        }

        if (await _repository.HasPendingAppointmentAsync(
                application.Id,
                request.TestTypeId,
                cancellationToken))
        {
            throw new ConflictException("An unfinished appointment already exists for this test.");
        }

        var fee = request.TestTypeId == 3
            ? await GetPracticalFeeAsync(
                application.LocalDrivingLicenseApplication!.LicenseClassId,
                cancellationToken)
            : testType.Fees
                ?? throw new InvalidOperationException("The test fee has not been configured.");
        if (fee < 0)
        {
            throw new InvalidOperationException("The selected test fee is misconfigured.");
        }

        Application? retakeApplication = null;
        decimal paidFees = fee;
        if (latestTest is not null)
        {
            var retakeType = await _repository.GetApplicationTypeAsync(
                    RetakeApplicationTypeId,
                    cancellationToken)
                ?? throw new InvalidOperationException("The retake application type is not configured.");
            if (retakeType.Fees < 0)
            {
                throw new InvalidOperationException("The retake application fee is misconfigured.");
            }

            retakeApplication = new Application
            {
                ApplicantPersonId = application.ApplicantPersonId,
                ApplicantPerson = application.ApplicantPerson,
                ApplicationTypeId = retakeType.Id,
                ApplicationType = retakeType,
                RelatedApplicationId = application.Id,
                RelatedApplication = application,
                ApplicationDate = ToDatabaseTimestamp(now),
                LastStatusDate = ToDatabaseTimestamp(now),
                PaidFees = retakeType.Fees,
                Status = ApplicationStatus.New,
                CreatedByUserId = actingUserId
            };
            _repository.AddApplication(retakeApplication);
        }

        var appointment = new TestAppointment
        {
            TestTypeId = request.TestTypeId,
            TestType = testType,
            ApplicationId = application.Id,
            Application = application,
            LocalDrivingLicenseApplicationId = application.LocalDrivingLicenseApplication?.Id,
            LocalDrivingLicenseApplication = application.LocalDrivingLicenseApplication,
            AppointmentDate = requestedAppointmentDate,
            PaidFees = paidFees,
            CreatedByUserId = actingUserId,
            IsLocked = false,
            RetakeTestApplication = retakeApplication
        };
        _repository.AddAppointment(appointment);
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("TestAppointments.Create", null, actingUserId),
            () => appointment.Id,
            cancellationToken);
        return ToResponse(appointment);
    }

    private async Task<decimal> GetPracticalFeeAsync(
        int licenseClassId,
        CancellationToken cancellationToken)
    {
        var fee = await _testTypeRepository.GetClassFeeAsync(3, licenseClassId, cancellationToken);
        return fee?.Fees
            ?? throw new ConflictException(
                $"The practical-test fee for license class {licenseClassId} has not been configured.");
    }

    private async Task<TestAppointment> FindAsync(int id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"Test appointment {id} was not found.");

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

    private static TestAppointmentResponse ToResponse(TestAppointment appointment) => new()
    {
        Id = appointment.Id,
        ApplicationNumber = appointment.ApplicationId,
        LocalApplicationId = appointment.LocalDrivingLicenseApplicationId,
        TestTypeId = appointment.TestTypeId,
        TestTypeTitle = appointment.TestType.Title,
        ApplicantNationalNo = appointment.Application.ApplicantPerson.NationalNO,
        ApplicantName = appointment.Application.ApplicantPerson.FullName(),
        LicenseClassId = appointment.LocalDrivingLicenseApplication?.LicenseClassId
            ?? appointment.Application.RelatedLicense?.LicenseClassId
            ?? 0,
        AppointmentDate = ToUtc(appointment.AppointmentDate),
        PaidFees = appointment.PaidFees,
        IsLocked = appointment.IsLocked,
        RetakeApplicationNumber = appointment.RetakeTestApplicationId
            ?? appointment.RetakeTestApplication?.Id,
        HasResult = appointment.Tests.Count > 0
    };
}