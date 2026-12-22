using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class LocalLicenseApplicationService : ILocalLicenseApplicationService
{
    private const int NewLocalLicenseApplicationTypeId = 1;
    private readonly ILocalLicenseApplicationRepository _repository;
    private readonly TimeProvider _timeProvider;

    public LocalLicenseApplicationService(
        ILocalLicenseApplicationRepository repository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<LocalLicenseApplicationResponse>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value))
        {
            throw new BusinessRuleException("The application status is invalid.");
        }

        var applications = await _repository.GetAllAsync(
            applicationNumber,
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            status,
            cancellationToken);
        await RecordActivityAsync("LocalLicenseApplications.List", null, actingUserId, cancellationToken);
        return applications.Select(ToResponse).ToList();
    }

    public async Task<LocalLicenseApplicationResponse> GetByApplicationNumberAsync(
        int applicationNumber,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await FindAsync(applicationNumber, cancellationToken);
        await RecordActivityAsync(
            "LocalLicenseApplications.View",
            applicationNumber,
            actingUserId,
            cancellationToken);
        return ToResponse(application);
    }

    public async Task<LocalLicenseApplicationResponse> CreateAsync(
        LocalLicenseApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var (person, licenseClass, applicationType) = await ValidateRequestAsync(
            request,
            excludedApplicationNumber: null,
            cancellationToken);

        var now = GetDatabaseTimestamp();
        var application = new Application
        {
            ApplicantPersonId = person.Id,
            ApplicantPerson = person,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            CreatedByUserId = actingUserId,
            ApplicationDate = now,
            LastStatusDate = now,
            Status = ApplicationStatus.New,
            PaidFees = applicationType.Fees + licenseClass.Fees
        };
        var localApplication = new LocalDrivingLicenseApplication
        {
            Application = application,
            LicenseClassId = licenseClass.Id,
            LicenseClass = licenseClass
        };
        var activity = CreateActivity("LocalLicenseApplications.Create", null, actingUserId);

        _repository.Add(localApplication);
        await _repository.SaveChangesAndRecordActivityAsync(localApplication, activity, cancellationToken);
        return ToResponse(localApplication);
    }

    public async Task<LocalLicenseApplicationResponse> UpdateAsync(
        int applicationNumber,
        LocalLicenseApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var localApplication = await FindAsync(applicationNumber, cancellationToken);
        if (localApplication.Application.Status != ApplicationStatus.New)
        {
            throw new ConflictException("Only a new application can be edited.");
        }

        var (person, licenseClass, _) = await ValidateRequestAsync(
            request,
            applicationNumber,
            cancellationToken);

        if (localApplication.LicenseClassId != licenseClass.Id)
        {
            localApplication.Application.PaidFees =
                localApplication.Application.ApplicationType.Fees + licenseClass.Fees;
        }

        localApplication.Application.ApplicantPersonId = person.Id;
        localApplication.Application.ApplicantPerson = person;
        localApplication.LicenseClassId = licenseClass.Id;
        localApplication.LicenseClass = licenseClass;

        _repository.AddActivity(CreateActivity(
            "LocalLicenseApplications.Update",
            applicationNumber,
            actingUserId));
        await _repository.SaveChangesAsync(cancellationToken);
        return ToResponse(localApplication);
    }

    public async Task CancelAsync(
        int applicationNumber,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var localApplication = await FindAsync(applicationNumber, cancellationToken);
        if (localApplication.Application.Status != ApplicationStatus.New)
        {
            throw new ConflictException("Only a new application can be canceled.");
        }

        localApplication.Application.Status = ApplicationStatus.Canceled;
        localApplication.Application.LastStatusDate = GetDatabaseTimestamp();
        _repository.AddActivity(CreateActivity(
            "LocalLicenseApplications.Cancel",
            applicationNumber,
            actingUserId));
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private async Task<(Person Person, LicenseClass LicenseClass, ApplicationType ApplicationType)>
        ValidateRequestAsync(
            LocalLicenseApplicationRequest request,
            int? excludedApplicationNumber,
            CancellationToken cancellationToken)
    {
        var person = await _repository.GetPersonByIdAsync(request.ApplicantPersonId, cancellationToken)
            ?? throw new BusinessRuleException("The selected applicant person does not exist.");
        var licenseClass = await _repository.GetLicenseClassByIdAsync(request.LicenseClassId, cancellationToken)
            ?? throw new BusinessRuleException("The selected license class does not exist.");
        var applicationType = await _repository.GetApplicationTypeByIdAsync(
                NewLocalLicenseApplicationTypeId,
                cancellationToken)
            ?? throw new InvalidOperationException("The new local license application type is not configured.");

        if (licenseClass.MinimumAllowedAge <= 0 || licenseClass.Fees < 0
            || applicationType.Fees < 0)
        {
            throw new InvalidOperationException("The selected license class or application type is misconfigured.");
        }

        var birthDate = person.DateOfBirth.Date;
        var today = _timeProvider.GetUtcNow().UtcDateTime.Date;
        if (birthDate > today)
        {
            throw new BusinessRuleException("The applicant's date of birth cannot be in the future.");
        }

        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age))
        {
            age--;
        }

        if (age < licenseClass.MinimumAllowedAge)
        {
            throw new BusinessRuleException(
                $"The applicant must be at least {licenseClass.MinimumAllowedAge} years old for this class.");
        }

        if (await _repository.HasLicenseForClassAsync(person.Id, licenseClass.Id, cancellationToken))
        {
            throw new ConflictException("The applicant already has a license in this class.");
        }

        if (await _repository.HasUnfinishedApplicationAsync(
                person.Id,
                NewLocalLicenseApplicationTypeId,
                excludedApplicationNumber,
                cancellationToken))
        {
            throw new ConflictException("The applicant already has an unfinished local license application.");
        }

        return (person, licenseClass, applicationType);
    }

    private async Task<LocalDrivingLicenseApplication> FindAsync(
        int applicationNumber,
        CancellationToken cancellationToken) =>
        await _repository.GetByApplicationNumberAsync(applicationNumber, cancellationToken)
        ?? throw new NotFoundException(
            $"Local license application {applicationNumber} was not found.");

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

    private DateTime GetDatabaseTimestamp()
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        return new DateTime(
            now.Year,
            now.Month,
            now.Day,
            now.Hour,
            now.Minute,
            now.Second,
            DateTimeKind.Unspecified);
    }

    private static DateTimeOffset ToUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static LocalLicenseApplicationResponse ToResponse(
        LocalDrivingLicenseApplication localApplication)
    {
        var application = localApplication.Application;
        return new LocalLicenseApplicationResponse
        {
            Id = localApplication.Id,
            ApplicationNumber = localApplication.ApplicationId,
            ApplicantPersonId = application.ApplicantPersonId,
            ApplicantNationalNo = application.ApplicantPerson.NationalNO,
            ApplicantName = application.ApplicantPerson.FullName(),
            LicenseClassId = localApplication.LicenseClassId,
            LicenseClassName = localApplication.LicenseClass.Name,
            ApplicationDate = ToUtc(application.ApplicationDate),
            ApplicationTypeId = application.ApplicationTypeId,
            ApplicationTypeTitle = application.ApplicationType.Title,
            Status = application.Status,
            LastStatusDate = ToUtc(application.LastStatusDate),
            PaidFees = application.PaidFees,
            CreatedByUserId = application.CreatedByUserId
        };
    }
}