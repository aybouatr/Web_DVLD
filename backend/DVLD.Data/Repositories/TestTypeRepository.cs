using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class TestTypeRepository(DvldDbContext context) : ITestTypeRepository
{
    public Task<List<TestType>> GetAllAsync(CancellationToken cancellationToken = default) =>
        context.TestTypes.AsNoTracking().OrderBy(item => item.Id).ToListAsync(cancellationToken);

    public Task<TestType?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.TestTypes.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<List<TestTypeClassFee>> GetClassFeesAsync(
        int testTypeId,
        CancellationToken cancellationToken = default) =>
        context.TestTypeClassFees.AsNoTracking()
            .Where(item => item.TestTypeId == testTypeId)
            .OrderBy(item => item.LicenseClassId)
            .ToListAsync(cancellationToken);

    public Task<TestTypeClassFee?> GetClassFeeAsync(
        int testTypeId,
        int licenseClassId,
        CancellationToken cancellationToken = default) =>
        context.TestTypeClassFees.FirstOrDefaultAsync(
            item => item.TestTypeId == testTypeId && item.LicenseClassId == licenseClassId,
            cancellationToken);

    public Task<bool> LicenseClassExistsAsync(
        int licenseClassId,
        CancellationToken cancellationToken = default) =>
        context.LicenseClasses.AnyAsync(item => item.Id == licenseClassId, cancellationToken);

    public void AddClassFee(TestTypeClassFee fee) => context.TestTypeClassFees.Add(fee);
    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) =>
        ActivityLogRepositoryHelper.SaveChangesAndRecordActivityAsync(
            context, activity, recordId, cancellationToken);
}
