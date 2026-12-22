using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class LicenseClassService : ILicenseClassService
{
    private readonly ILicenseClassRepository _repository;
    private readonly TimeProvider _timeProvider;

    public LicenseClassService(ILicenseClassRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<LicenseClassResponse>> GetAllAsync(
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var classes = await _repository.GetAllAsync(cancellationToken);
        await RecordActivityAsync("LicenseClasses.List", null, actingUserId, cancellationToken);
        return classes.Select(ToResponse).ToList();
    }

    public async Task<LicenseClassResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var licenseClass = await FindAsync(id, cancellationToken);
        await RecordActivityAsync("LicenseClasses.View", id, actingUserId, cancellationToken);
        return ToResponse(licenseClass);
    }

    public async Task UpdateAsync(
        int id,
        LicenseClassRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var licenseClass = await FindAsync(id, cancellationToken);
        if (request.MinimumAllowedAge <= 0
            || request.ValidityYears <= 0
            || request.Fees < 0
            || request.Fees > 99999999.9999m
            || decimal.Round(request.Fees, 4) != request.Fees)
        {
            throw new BusinessRuleException("The license class values are invalid.");
        }

        licenseClass.MinimumAllowedAge = request.MinimumAllowedAge;
        licenseClass.DefaultValidityLength = request.ValidityYears;
        licenseClass.Fees = request.Fees;
        await _repository.SaveChangesAndRecordActivityAsync(
            CreateActivity("LicenseClasses.Update", id, actingUserId),
            () => id,
            cancellationToken);
    }

    private async Task<LicenseClass> FindAsync(int id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"License class {id} was not found.");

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

    private static LicenseClassResponse ToResponse(LicenseClass licenseClass) => new()
    {
        Id = licenseClass.Id,
        Name = licenseClass.Name,
        Description = licenseClass.Description,
        MinimumAllowedAge = licenseClass.MinimumAllowedAge,
        ValidityYears = licenseClass.DefaultValidityLength,
        Fees = licenseClass.Fees
    };
}
