using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class ApplicationService : IApplicationService
{
    private readonly IApplicationRepository _applicationRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly TimeProvider _timeProvider;

    public ApplicationService(
        IApplicationRepository applicationRepository,
        IActivityLogRepository activityLogRepository,
        TimeProvider timeProvider)
    {
        _applicationRepository = applicationRepository;
        _activityLogRepository = activityLogRepository;
        _timeProvider = timeProvider;
    }

    public async Task<List<ApplicationResponse>> GetAllAsync(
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

        var applications = await _applicationRepository.GetAllAsync(
            applicationNumber,
            string.IsNullOrWhiteSpace(nationalNo) ? null : nationalNo.Trim(),
            status,
            cancellationToken);
        await RecordActivityAsync("Applications.List", null, actingUserId, cancellationToken);
        return applications.Select(ToResponse).ToList();
    }

    public async Task<ApplicationResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await FindApplicationAsync(id, cancellationToken);
        await RecordActivityAsync("Applications.View", id, actingUserId, cancellationToken);
        return ToResponse(application);
    }

    public async Task<ApplicationResponse> CreateAsync(ApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.Status != ApplicationStatus.New)
        {
            throw new BusinessRuleException("An application must start with status New (1).");
        }

        var type = await ValidateBusinessRulesAsync(request, null, cancellationToken);
        var now = GetDatabaseTimestamp();
        var application = new Application
        {
            ApplicantPersonId = request.ApplicantPersonId,
            ApplicationTypeId = type.Id,
            ApplicationType = type,
            CreatedByUserId = request.CreatedByUserId,
            Status = ApplicationStatus.New,
            ApplicationDate = now,
            LastStatusDate = now,
            PaidFees = type.Fees
        };

        _applicationRepository.Add(application);
        await _applicationRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Applications.Create", application.Id, actingUserId, cancellationToken);
        return ToResponse(application);
    }

    public async Task UpdateAsync(
        int id,
        ApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await FindApplicationAsync(id, cancellationToken);
        var type = await ValidateBusinessRulesAsync(request, id, cancellationToken);

        if (application.Status != request.Status)
        {
            application.LastStatusDate = GetDatabaseTimestamp();
        }

        // Keep the historical fee unless the application switches to another type.
        if (application.ApplicationTypeId != type.Id)
        {
            application.PaidFees = type.Fees;
        }

        application.ApplicantPersonId = request.ApplicantPersonId;
        application.ApplicationTypeId = type.Id;
        application.ApplicationType = type;
        application.CreatedByUserId = request.CreatedByUserId;
        application.Status = request.Status;

        await _applicationRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Applications.Update", id, actingUserId, cancellationToken);
    }

    public async Task DeleteAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await FindApplicationAsync(id, cancellationToken);
        _applicationRepository.Remove(application);
        await _applicationRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Applications.Delete", id, actingUserId, cancellationToken);
    }

    private async Task<Application> FindApplicationAsync(int id, CancellationToken cancellationToken)
    {
        return await _applicationRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Application with ID {id} was not found.");
    }

    private async Task<ApplicationType> ValidateBusinessRulesAsync(
        ApplicationRequest request,
        int? excludedApplicationId,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Status))
        {
            throw new BusinessRuleException("Status must be New (1), Canceled (2), or Completed (3).");
        }

        if (!await _applicationRepository.PersonExistsAsync(request.ApplicantPersonId, cancellationToken))
        {
            throw new BusinessRuleException("The selected applicant person does not exist.");
        }

        var type = await _applicationRepository.GetTypeByIdAsync(request.ApplicationTypeId, cancellationToken)
            ?? throw new BusinessRuleException("The selected application type does not exist.");

        if (type.Fees < 0)
        {
            throw new BusinessRuleException("The selected application type has an invalid fee.");
        }

        if (request.Status == ApplicationStatus.New
            && await _applicationRepository.HasUnfinishedApplicationAsync(
                request.ApplicantPersonId,
                type.Id,
                excludedApplicationId,
                cancellationToken))
        {
            throw new ConflictException(
                "The applicant already has an unfinished application of this type.");
        }

        if (!await _applicationRepository.UserExistsAsync(request.CreatedByUserId, cancellationToken))
        {
            throw new BusinessRuleException("The selected creator user does not exist.");
        }

        return type;
    }

    private async Task RecordActivityAsync(
        string action,
        int? recordId,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        _activityLogRepository.AddActivity(new ActivityLog
        {
            UserId = actingUserId,
            Action = action,
            RecordId = recordId,
            OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
        });
        await _activityLogRepository.SaveChangesAsync(cancellationToken);
    }

    private static DateTime GetDatabaseTimestamp()
    {
        // Match the existing timestamp(0) columns, storing UTC clock values without a time zone.
        var now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Unspecified);
    }

    private static ApplicationResponse ToResponse(Application application) => new()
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
        RelatedApplicationId = application.RelatedApplicationId,
        RelatedLicenseId = application.RelatedLicenseId
    };

}
