using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IApplicationService
{
    Task<List<ApplicationResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApplicationResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> CreateAsync(ApplicationRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, ApplicationRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<List<ApplicationTypeResponse>> GetTypesAsync(CancellationToken cancellationToken = default);
    Task<ApplicationTypeResponse> GetTypeByIdAsync(int id, CancellationToken cancellationToken = default);
}
