using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IApplicationTypeService
{
    Task<List<ApplicationTypeResponse>> GetAllAsync(int actingUserId, CancellationToken cancellationToken = default);
    Task<ApplicationTypeResponse> GetByIdAsync(int id, int actingUserId, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, ApplicationTypeRequest request, int actingUserId,
        CancellationToken cancellationToken = default);
}
