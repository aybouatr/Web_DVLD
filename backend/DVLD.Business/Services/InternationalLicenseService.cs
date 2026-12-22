using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class InternationalLicenseService : IInternationalLicenseService
{
    private const int InternationalLicenseApplicationTypeId = 6;
    private readonly IInternationalLicenseRepository _repository;
    private readonly TimeProvider _timeProvider;

    public InternationalLicenseService(
        IInternationalLicenseRepository repository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<InternationalLicenseResponse>> GetAllAsync(
        int? internationalLicenseId,
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var licenses = await _repository.GetAllAsync(
            internationalLicenseId,
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            cancellationToken);
        await RecordActivityAsync("InternationalLicenses.List", null, actingUserId, cancellationToken);
        return licenses.Select(ToResponse).ToList();
    }

    public async Task<InternationalLicenseResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var license = await FindAsync(id, cancellationToken);
        await RecordActivityAsync("InternationalLicenses.View", id, actingUserId, cancellationToken);
        return ToResponse(license);
    }

    public async Task<InternationalLicenseResponse> IssueAsync(
        InternationalLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var setting = await _repository.GetSettingsAsync(cancellationToken)
            ?? throw new InvalidOperationException("International-license settings are not initialized.");
        if (setting.ValidityYears is null or <= 0)
        {
            throw new ConflictException(
                "International-license validity must be configured before issuing a license.");
        }

        var domesticLicense = await _repository.GetDomesticLicenseAsync(request.LicenseId, cancellationToken)
            ?? throw new BusinessRuleException("The selected domestic license does not exist.");
        var now = _timeProvider.GetUtcNow();
        if (domesticLicense.LicenseClassId != 3
            || !domesticLicense.IsActive
            || domesticLicense.ExpirationDate <= now.UtcDateTime)
        {
            throw new ConflictException("An active, unexpired class 3 license is required.");
        }

        if (await _repository.HasActiveDetentionAsync(domesticLicense.Id, cancellationToken))
        {
            throw new ConflictException("A detained license cannot be used to issue an international license.");
        }

        if (await _repository.HasActiveInternationalLicenseAsync(domesticLicense.DriverId, cancellationToken))
        {
            throw new ConflictException(
                "Cancel the driver's active international license before issuing another.");
        }

        var applicationType = await _repository.GetApplicationTypeAsync(
                InternationalLicenseApplicationTypeId,
                cancellationToken)
            ?? throw new InvalidOperationException("The international-license application type is not configured.");
        if (applicationType.Fees < 0)
        {
            throw new InvalidOperationException("The international-license fee is misconfigured.");
        }

        var issueDate = ToDatabaseTimestamp(now);
        var application = new Application
        {
            ApplicantPersonId = domesticLicense.Driver.PersonId,
            ApplicantPerson = domesticLicense.Driver.Person,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            ApplicationDate = issueDate,
            LastStatusDate = issueDate,
            PaidFees = applicationType.Fees,
            Status = ApplicationStatus.Completed,
            CreatedByUserId = actingUserId
        };
        var internationalLicense = new InternationalLicense
        {
            Application = application,
            Driver = domesticLicense.Driver,
            License = domesticLicense,
            IssueDate = issueDate,
            ExpirationDate = ToDatabaseTimestamp(now.AddYears(setting.ValidityYears.Value)),
            IsActive = true,
            CreatedByUserId = actingUserId
        };
        _repository.AddApplication(application);
        _repository.AddInternationalLicense(internationalLicense);
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("InternationalLicenses.Issue", null, actingUserId),
            () => internationalLicense.Id,
            cancellationToken);
        return ToResponse(internationalLicense);
    }

    public async Task CancelAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var license = await FindAsync(id, cancellationToken);
        if (!license.IsActive)
        {
            throw new ConflictException("The international license is already inactive.");
        }

        license.IsActive = false;
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("InternationalLicenses.Cancel", id, actingUserId),
            () => id,
            cancellationToken);
    }

    public async Task<InternationalLicenseSettingsResponse> GetSettingsAsync(
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetSettingsAsync(cancellationToken)
            ?? throw new InvalidOperationException("International-license settings are not initialized.");
        await RecordActivityAsync(
            "InternationalLicenses.ViewSettings",
            settings.Id,
            actingUserId,
            cancellationToken);
        return new InternationalLicenseSettingsResponse { ValidityYears = settings.ValidityYears };
    }

    public async Task UpdateSettingsAsync(
        InternationalLicenseSettingsRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.ValidityYears <= 0)
        {
            throw new BusinessRuleException("Validity must be a positive number of years.");
        }

        var settings = await _repository.GetSettingsAsync(cancellationToken)
            ?? throw new InvalidOperationException("International-license settings are not initialized.");
        settings.ValidityYears = request.ValidityYears;
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("InternationalLicenses.UpdateSettings", settings.Id, actingUserId),
            () => settings.Id,
            cancellationToken);
    }

    private async Task<InternationalLicense> FindAsync(int id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"International license {id} was not found.");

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

    private static InternationalLicenseResponse ToResponse(InternationalLicense license)
    {
        var person = license.Driver.Person;
        return new InternationalLicenseResponse
        {
            Id = license.Id,
            ApplicationNumber = license.ApplicationId,
            DriverId = license.DriverId,
            DomesticLicenseId = license.LicenseId,
            ApplicantNationalNo = person.NationalNO,
            ApplicantName = person.FullName(),
            IssueDate = ToUtc(license.IssueDate),
            ExpirationDate = ToUtc(license.ExpirationDate),
            IsActive = license.IsActive,
            CreatedByUserId = license.CreatedByUserId
        };
    }
}