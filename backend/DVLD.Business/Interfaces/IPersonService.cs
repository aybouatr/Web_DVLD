using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IPersonService
{
    Task<List<PersonResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PersonResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PersonResponse> CreateAsync(PersonRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, PersonRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
