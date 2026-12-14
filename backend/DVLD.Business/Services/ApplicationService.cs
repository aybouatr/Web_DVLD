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

    public ApplicationService(IApplicationRepository applicationRepository)
    {
        _applicationRepository = applicationRepository;
    }

    public async Task<List<ApplicationResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var applications = await _applicationRepository.GetAllAsync(cancellationToken);
        return applications.Select(ToResponse).ToList();
    }

    public async Task<ApplicationResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return ToResponse(await FindApplicationAsync(id, cancellationToken));
    }

    public async Task<ApplicationResponse> CreateAsync(ApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Status != ApplicationStatus.New)
        {
            throw new BusinessRuleException("An application must start with status New (1).");
        }

        var type = await ValidateBusinessRulesAsync(request, cancellationToken);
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
        return ToResponse(application);
    }

    public async Task UpdateAsync(int id, ApplicationRequest request, CancellationToken cancellationToken = default)
    {
        var application = await FindApplicationAsync(id, cancellationToken);
        var type = await ValidateBusinessRulesAsync(request, cancellationToken);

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
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var application = await FindApplicationAsync(id, cancellationToken);
        _applicationRepository.Remove(application);
        await _applicationRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<ApplicationTypeResponse>> GetTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await _applicationRepository.GetTypesAsync(cancellationToken);
        return types.Select(ToTypeResponse).ToList();
    }

    public async Task<ApplicationTypeResponse> GetTypeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var type = await _applicationRepository.GetTypeByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Application type with ID {id} was not found.");
        return ToTypeResponse(type);
    }

    private async Task<Application> FindApplicationAsync(int id, CancellationToken cancellationToken)
    {
        return await _applicationRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Application with ID {id} was not found.");
    }

    private async Task<ApplicationType> ValidateBusinessRulesAsync(ApplicationRequest request,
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

        if (!await _applicationRepository.UserExistsAsync(request.CreatedByUserId, cancellationToken))
        {
            throw new BusinessRuleException("The selected creator user does not exist.");
        }

        return type;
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
        CreatedByUserId = application.CreatedByUserId
    };

    private static ApplicationTypeResponse ToTypeResponse(ApplicationType type) => new()
    {
        Id = type.Id,
        Title = type.Title,
        Fees = type.Fees
    };
}
