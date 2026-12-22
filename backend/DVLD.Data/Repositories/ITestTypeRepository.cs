using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface ITestTypeRepository : IActivityLogRepository
{
    Task<List<TestType>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TestType?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<TestTypeClassFee>> GetClassFeesAsync(
        int testTypeId,
        CancellationToken cancellationToken = default);
    Task<TestTypeClassFee?> GetClassFeeAsync(
        int testTypeId,
        int licenseClassId,
        CancellationToken cancellationToken = default);
    Task<bool> LicenseClassExistsAsync(int licenseClassId, CancellationToken cancellationToken = default);
    void AddClassFee(TestTypeClassFee fee);
}
