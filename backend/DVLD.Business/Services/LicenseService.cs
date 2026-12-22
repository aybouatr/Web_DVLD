using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class LicenseService : ILicenseService
{
    private const int NewLocalLicenseApplicationTypeId = 1;
    private const int RenewalApplicationTypeId = 2;
    private const int LostReplacementApplicationTypeId = 3;
    private const int DamagedReplacementApplicationTypeId = 4;
    private readonly ILicenseRepository _repository;
    private readonly TimeProvider _timeProvider;

    public LicenseService(ILicenseRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<LicenseResponse>> GetAllAsync(
        int? licenseNumber,
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var licenses = await _repository.GetAllAsync(
            licenseNumber,
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            cancellationToken);
        await RecordActivityAsync("Licenses.List", null, actingUserId, cancellationToken);
        return licenses.Select(license => LicenseMapping.ToResponse(license, license.Driver.Person)).ToList();
    }

    public async Task<LicenseResponse> GetByLicenseNumberAsync(
        int licenseNumber,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var license = await _repository.GetByIdAsync(licenseNumber, cancellationToken)
            ?? throw new NotFoundException($"License {licenseNumber} was not found.");
        await RecordActivityAsync("Licenses.View", licenseNumber, actingUserId, cancellationToken);
        return LicenseMapping.ToResponse(license, license.Driver.Person);
    }

    public async Task<LicenseResponse> IssueAsync(
        int applicationNumber,
        IssueLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var localApplication = await _repository.GetLocalApplicationAsync(
                applicationNumber,
                cancellationToken)
            ?? throw new NotFoundException(
                $"Local license application {applicationNumber} was not found.");
        var application = localApplication.Application;

        if (application.Status != ApplicationStatus.New
            || application.ApplicationTypeId != NewLocalLicenseApplicationTypeId)
        {
            throw new ConflictException("Only a new local license application can be issued.");
        }

        if (localApplication.LicenseClass.DefaultValidityLength <= 0
            || localApplication.LicenseClass.Fees < 0)
        {
            throw new InvalidOperationException("The selected license class is misconfigured.");
        }

        if (!await _repository.HasPassedRequiredTestsInSequenceAsync(
                localApplication.Id,
                cancellationToken))
        {
            throw new ConflictException(
                "Vision, theory, and practical tests must all be passed in that order before issuing a license.");
        }

        var person = application.ApplicantPerson;
        if (await _repository.HasLicenseForClassAsync(
                person.Id,
                localApplication.LicenseClassId,
                cancellationToken))
        {
            throw new ConflictException("The applicant already has a license in this class.");
        }

        var driver = await _repository.GetDriverByPersonIdAsync(person.Id, cancellationToken);
        var now = GetDatabaseTimestamp();
        if (driver is null)
        {
            driver = new Driver
            {
                PersonId = person.Id,
                Person = person,
                CreatedByUserId = actingUserId,
                CreatedDate = now
            };
            _repository.AddDriver(driver);
        }

        var license = new License
        {
            ApplicationId = application.Id,
            DriverId = driver.Id,
            Driver = driver,
            LicenseClassId = localApplication.LicenseClassId,
            LicenseClass = localApplication.LicenseClass,
            IssueDate = now,
            ExpirationDate = now.AddYears(localApplication.LicenseClass.DefaultValidityLength),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            PaidFees = localApplication.LicenseClass.Fees,
            IsActive = true,
            IssueReason = LicenseIssueReason.New,
            CreatedByUserId = actingUserId
        };
        application.Status = ApplicationStatus.Completed;
        application.LastStatusDate = now;
        _repository.AddLicense(license);

        var activity = CreateActivity("Licenses.Issue", null, actingUserId);
        await _repository.SaveChangesAndRecordActivityAsync(license, activity, cancellationToken);
        return LicenseMapping.ToResponse(license, license.Driver.Person);
    }

    public async Task<ApplicationResponse> CreateRenewalApplicationAsync(
        int licenseNumber,
        RenewLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!request.LicenseSurrendered)
        {
            throw new BusinessRuleException("The expired license must be surrendered before renewal.");
        }

        var oldLicense = await FindLicenseAsync(licenseNumber, cancellationToken);
        var now = GetDatabaseTimestamp();
        if (!oldLicense.IsActive || oldLicense.ExpirationDate > now)
        {
            throw new ConflictException("Only an active, expired license can be renewed.");
        }

        if (await _repository.HasUnfinishedApplicationAsync(
                oldLicense.Driver.PersonId,
                RenewalApplicationTypeId,
                cancellationToken))
        {
            throw new ConflictException("An unfinished renewal application already exists.");
        }

        var applicationType = await GetApplicationTypeAsync(RenewalApplicationTypeId, cancellationToken);
        var application = new Application
        {
            ApplicantPersonId = oldLicense.Driver.PersonId,
            ApplicantPerson = oldLicense.Driver.Person,
            ApplicationDate = now,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            LastStatusDate = now,
            PaidFees = applicationType.Fees,
            CreatedByUserId = actingUserId,
            RelatedLicenseId = oldLicense.Id,
            RelatedLicense = oldLicense,
            Status = ApplicationStatus.New
        };
        _repository.AddApplication(application);
        await _repository.SaveApplicationAndRecordActivityAsync(
            application,
            CreateActivity("Licenses.RenewalApplication", null, actingUserId),
            cancellationToken);

        return ToApplicationResponse(application);
    }

    public async Task<LicenseResponse> IssueRenewalAsync(
        int applicationNumber,
        IssueLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await _repository.GetApplicationAsync(applicationNumber, cancellationToken)
            ?? throw new NotFoundException($"Renewal application {applicationNumber} was not found.");
        var oldLicense = application.RelatedLicense;
        if (application.ApplicationTypeId != RenewalApplicationTypeId
            || application.Status != ApplicationStatus.New
            || oldLicense is null
            || !oldLicense.IsActive
            || oldLicense.ExpirationDate > GetDatabaseTimestamp())
        {
            throw new ConflictException("Only a valid, unfinished renewal application can be issued.");
        }

        if (!await _repository.HasPassedVisionTestAsync(application.Id, cancellationToken))
        {
            throw new ConflictException("The renewal vision test must be passed before issuing the license.");
        }

        var now = GetDatabaseTimestamp();
        var licenseClass = oldLicense.LicenseClass;
        if (licenseClass.DefaultValidityLength <= 0)
        {
            throw new InvalidOperationException("The selected license class is misconfigured.");
        }

        oldLicense.IsActive = false;
        application.Status = ApplicationStatus.Completed;
        application.LastStatusDate = now;
        var license = CreateFollowUpLicense(
            application,
            oldLicense,
            licenseClass,
            now,
            now.AddYears(licenseClass.DefaultValidityLength),
            request,
            LicenseIssueReason.Renewal,
            actingUserId);
        _repository.AddLicense(license);

        await _repository.SaveChangesAndRecordActivityAsync(
            license,
            CreateActivity("Licenses.Renewal", null, actingUserId),
            cancellationToken);
        return LicenseMapping.ToResponse(license, license.Driver.Person);
    }

    public async Task<LicenseResponse> ReplaceAsync(
        int licenseNumber,
        ReplaceLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new BusinessRuleException("Replacement reason must be Lost or Damaged.");
        }

        var issueReason = request.Reason.Trim().ToLowerInvariant() switch
        {
            "lost" => LicenseIssueReason.ReplacementForLost,
            "damaged" => LicenseIssueReason.ReplacementForDamaged,
            _ => (LicenseIssueReason?)null
        };
        if (!issueReason.HasValue)
        {
            throw new BusinessRuleException("Replacement reason must be Lost or Damaged.");
        }
        var reason = issueReason.Value;

        if (reason == LicenseIssueReason.ReplacementForDamaged && !request.LicenseSurrendered)
        {
            throw new BusinessRuleException("The damaged license must be surrendered before replacement.");
        }

        var oldLicense = await FindLicenseAsync(licenseNumber, cancellationToken);
        var now = GetDatabaseTimestamp();
        if (!oldLicense.IsActive || oldLicense.ExpirationDate <= now)
        {
            throw new ConflictException("Only an active, unexpired license can be replaced.");
        }

        if (reason == LicenseIssueReason.ReplacementForLost
            && await _repository.HasActiveDetentionAsync(licenseNumber, cancellationToken))
        {
            throw new ConflictException("A detained license cannot be replaced.");
        }

        var applicationTypeId = reason == LicenseIssueReason.ReplacementForLost
            ? LostReplacementApplicationTypeId
            : DamagedReplacementApplicationTypeId;
        if (await _repository.HasUnfinishedApplicationAsync(
                oldLicense.Driver.PersonId,
                applicationTypeId,
                cancellationToken))
        {
            throw new ConflictException("An unfinished replacement application already exists.");
        }

        var applicationType = await GetApplicationTypeAsync(applicationTypeId, cancellationToken);
        var application = new Application
        {
            ApplicantPersonId = oldLicense.Driver.PersonId,
            ApplicantPerson = oldLicense.Driver.Person,
            ApplicationDate = now,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            LastStatusDate = now,
            PaidFees = applicationType.Fees,
            CreatedByUserId = actingUserId,
            RelatedLicenseId = oldLicense.Id,
            RelatedLicense = oldLicense,
            Status = ApplicationStatus.Completed
        };

        oldLicense.IsActive = false;
        var replacement = CreateFollowUpLicense(
            application,
            oldLicense,
            oldLicense.LicenseClass,
            now,
            oldLicense.ExpirationDate,
            new IssueLicenseRequest { Notes = request.Notes },
            reason,
            actingUserId);
        _repository.AddApplication(application);
        _repository.AddLicense(replacement);
        await _repository.SaveChangesAndRecordActivityAsync(
            replacement,
            CreateActivity(
                reason == LicenseIssueReason.ReplacementForLost
                    ? "Licenses.ReplaceLost"
                    : "Licenses.ReplaceDamaged",
                null,
                actingUserId),
            cancellationToken);
        return LicenseMapping.ToResponse(replacement, replacement.Driver.Person);
    }

    private async Task<License> FindLicenseAsync(int licenseNumber, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(licenseNumber, cancellationToken)
        ?? throw new NotFoundException($"License {licenseNumber} was not found.");

    private async Task<ApplicationType> GetApplicationTypeAsync(
        int applicationTypeId,
        CancellationToken cancellationToken)
    {
        var applicationType = await _repository.GetApplicationTypeAsync(applicationTypeId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Application type {applicationTypeId} has not been initialized.");
        if (applicationType.Fees < 0)
        {
            throw new InvalidOperationException(
                $"Application type {applicationTypeId} has an invalid fee.");
        }

        return applicationType;
    }

    private License CreateFollowUpLicense(
        Application application,
        License oldLicense,
        LicenseClass licenseClass,
        DateTime issueDate,
        DateTime expirationDate,
        IssueLicenseRequest request,
        LicenseIssueReason issueReason,
        int actingUserId) => new()
    {
        ApplicationId = application.Id,
        Application = application,
        DriverId = oldLicense.DriverId,
        Driver = oldLicense.Driver,
        LicenseClassId = oldLicense.LicenseClassId,
        LicenseClass = licenseClass,
        IssueDate = issueDate,
        ExpirationDate = expirationDate,
        Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
        PaidFees = 0,
        IsActive = true,
        IssueReason = issueReason,
        CreatedByUserId = actingUserId
    };

    private static ApplicationResponse ToApplicationResponse(Application application) => new()
    {
        Id = application.Id,
        ApplicantPersonId = application.ApplicantPersonId,
        ApplicationDate = DateTime.SpecifyKind(application.ApplicationDate, DateTimeKind.Utc),
        ApplicationTypeId = application.ApplicationTypeId,
        ApplicationTypeTitle = application.ApplicationType.Title,
        Status = application.Status,
        LastStatusDate = DateTime.SpecifyKind(application.LastStatusDate, DateTimeKind.Utc),
        PaidFees = application.PaidFees,
        CreatedByUserId = application.CreatedByUserId,
        RelatedLicenseId = application.RelatedLicenseId
    };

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

}