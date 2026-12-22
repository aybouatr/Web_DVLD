using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class DetentionService : IDetentionService
{
    private const int DetentionReleaseApplicationTypeId = 5;
    private readonly IDetentionRepository _repository;
    private readonly TimeProvider _timeProvider;

    public DetentionService(IDetentionRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<DetentionResponse>> GetAllAsync(
        int? licenseId,
        bool? isReleased,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var records = await _repository.GetAllAsync(licenseId, isReleased, cancellationToken);
        await RecordActivityAsync("Detentions.List", null, actingUserId, cancellationToken);
        return records.Select(ToResponse).ToList();
    }

    public async Task<DetentionResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var detention = await FindAsync(id, cancellationToken);
        await RecordActivityAsync("Detentions.View", id, actingUserId, cancellationToken);
        return ToResponse(detention);
    }

    public async Task<DetentionResponse> DetainAsync(
        DetentionRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.FineFees <= 0
            || request.FineFees > 99999999.9999m
            || decimal.Round(request.FineFees, 4) != request.FineFees
            || string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new BusinessRuleException("A positive fine and a reason are required.");
        }

        var license = await _repository.GetLicenseAsync(request.LicenseId, cancellationToken)
            ?? throw new BusinessRuleException("The selected license does not exist.");
        var now = _timeProvider.GetUtcNow();
        if (!license.IsActive || license.ExpirationDate <= now.UtcDateTime)
        {
            throw new ConflictException("Only a current, active license can be detained.");
        }

        if (await _repository.HasActiveDetentionAsync(license.Id, cancellationToken))
        {
            throw new ConflictException("The license is already detained.");
        }

        var detention = new DetainedLicense
        {
            LicenseId = license.Id,
            DetainDate = ToDatabaseTimestamp(now),
            FineFees = request.FineFees,
            Reason = request.Reason.Trim(),
            CreatedByUserId = actingUserId,
            IsReleased = false
        };
        _repository.AddDetention(detention);
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("Detentions.Create", null, actingUserId),
            () => detention.Id,
            cancellationToken);
        return ToResponse(detention, license);
    }

    public async Task ReleaseAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var detention = await FindAsync(id, cancellationToken);
        if (detention.IsReleased)
        {
            throw new ConflictException("The detention has already been released.");
        }

        var applicationType = await _repository.GetApplicationTypeAsync(
                DetentionReleaseApplicationTypeId,
                cancellationToken)
            ?? throw new InvalidOperationException("The detention-release application type is not configured.");
        if (applicationType.Fees < 0 || detention.FineFees <= 0)
        {
            throw new InvalidOperationException("The detention-release fees are misconfigured.");
        }

        var now = _timeProvider.GetUtcNow();
        var person = detention.License.Driver.Person;
        var application = new Application
        {
            ApplicantPersonId = person.Id,
            ApplicantPerson = person,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            ApplicationDate = ToDatabaseTimestamp(now),
            LastStatusDate = ToDatabaseTimestamp(now),
            PaidFees = applicationType.Fees + detention.FineFees,
            Status = ApplicationStatus.Completed,
            CreatedByUserId = actingUserId
        };
        _repository.AddApplication(application);

        detention.IsReleased = true;
        detention.ReleaseDate = ToDatabaseTimestamp(now);
        detention.ReleasedByUserId = actingUserId;
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("Detentions.Release", id, actingUserId),
            () =>
            {
                detention.ReleaseApplicationId = application.Id;
                return id;
            },
            cancellationToken);
    }

    private async Task<DetainedLicense> FindAsync(int id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"Detention {id} was not found.");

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

    private static DetentionResponse ToResponse(DetainedLicense detention) =>
        ToResponse(detention, detention.License);

    private static DetentionResponse ToResponse(DetainedLicense detention, License license)
    {
        var person = license.Driver.Person;
        return new DetentionResponse
        {
            Id = detention.Id,
            LicenseId = detention.LicenseId,
            DriverId = license.DriverId,
            ApplicantNationalNo = person.NationalNO,
            ApplicantName = person.FullName(),
            DetainDate = ToUtc(detention.DetainDate),
            FineFees = detention.FineFees,
            Reason = detention.Reason,
            IsReleased = detention.IsReleased,
            ReleaseDate = detention.ReleaseDate.HasValue ? ToUtc(detention.ReleaseDate.Value) : null,
            ReleaseApplicationNumber = detention.ReleaseApplicationId,
            CreatedByUserId = detention.CreatedByUserId,
            ReleasedByUserId = detention.ReleasedByUserId
        };
    }
}