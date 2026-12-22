using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class ApplicationTypeService : IApplicationTypeService
{
    private readonly IApplicationTypeRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ApplicationTypeService(IApplicationTypeRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<List<ApplicationTypeResponse>> GetAllAsync(int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var types = await _repository.GetAllAsync(cancellationToken);
        await RecordActivityAsync("ApplicationTypes.List", null, actingUserId, cancellationToken);
        return types.Select(ToResponse).ToList();
    }

    public async Task<ApplicationTypeResponse> GetByIdAsync(int id, int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var type = await FindAsync(id, cancellationToken);
        await RecordActivityAsync("ApplicationTypes.View", id, actingUserId, cancellationToken);
        return ToResponse(type);
    }

    public async Task UpdateAsync(int id, ApplicationTypeRequest request, int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var type = await FindAsync(id, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 150)
        {
            throw new BusinessRuleException("Title must contain between 1 and 150 characters after trimming.");
        }
        if (request.Fees is not { } fees || fees < 0 || fees > 99999999.9999m || decimal.Round(fees, 4) != fees)
        {
            throw new BusinessRuleException("Fees must be between 0 and 99999999.9999 with at most 4 decimal places.");
        }

        type.Title = request.Title.Trim();
        type.Fees = fees;
        // The tracked edit and its audit entry are committed by the same SaveChanges call.
        await RecordActivityAsync("ApplicationTypes.Update", id, actingUserId, cancellationToken);
    }

    private async Task<ApplicationType> FindAsync(int id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"Application type with ID {id} was not found.");

    private async Task RecordActivityAsync(string action, int? recordId, int actingUserId,
        CancellationToken cancellationToken)
    {
        _repository.AddActivity(new ActivityLog
        {
            UserId = actingUserId,
            Action = action,
            RecordId = recordId,
            OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
        });
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private static ApplicationTypeResponse ToResponse(ApplicationType type) => new()
    {
        Id = type.Id, Title = type.Title, Fees = type.Fees
    };
}
