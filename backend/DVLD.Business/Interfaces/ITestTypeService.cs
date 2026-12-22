using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface ITestTypeService
{
    Task<List<TestTypeResponse>> GetAllAsync(
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<TestTypeResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task UpdateFeesAsync(
        int id,
        TestTypeRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task UpdateClassFeeAsync(
        int id,
        int licenseClassId,
        TestTypeClassFeeRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}
