using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class InternationalLicenseRepository(DvldDbContext context) : IInternationalLicenseRepository
{
    public Task<List<InternationalLicense>> GetAllAsync(
        int? internationalLicenseId,
        string? nationalNo,
        CancellationToken cancellationToken = default)
    {
        var query = GetDetailsQuery().AsNoTracking();
        if (internationalLicenseId.HasValue)
        {
            query = query.Where(item => item.Id == internationalLicenseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(item => item.Driver.Person.NationalNO == nationalNo);
        }

        return query.OrderByDescending(item => item.IssueDate)
            .ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<InternationalLicense?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        GetDetailsQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<License?> GetDomesticLicenseAsync(
        int licenseId,
        CancellationToken cancellationToken = default) =>
        context.Licenses
            .Include(item => item.Driver)
                .ThenInclude(item => item.Person)
            .Include(item => item.LicenseClass)
            .FirstOrDefaultAsync(item => item.Id == licenseId, cancellationToken);

    public Task<ApplicationType?> GetApplicationTypeAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        context.ApplicationTypes.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<InternationalLicenseSetting?> GetSettingsAsync(
        CancellationToken cancellationToken = default) =>
        context.InternationalLicenseSettings.FirstOrDefaultAsync(item => item.Id == 1, cancellationToken);

    public Task<bool> HasActiveDetentionAsync(
        int licenseId,
        CancellationToken cancellationToken = default) =>
        context.DetainedLicenses.AnyAsync(
            item => item.LicenseId == licenseId && !item.IsReleased,
            cancellationToken);

    public Task<bool> HasActiveInternationalLicenseAsync(
        int driverId,
        CancellationToken cancellationToken = default) =>
        context.InternationalLicenses.AnyAsync(
            item => item.DriverId == driverId && item.IsActive,
            cancellationToken);

    public void AddInternationalLicense(InternationalLicense license) =>
        context.InternationalLicenses.Add(license);

    public void AddApplication(Application application) => context.Applications.Add(application);
    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) =>
        ActivityLogRepositoryHelper.SaveChangesAndRecordActivityAsync(
            context, activity, recordId, cancellationToken);

    private IQueryable<InternationalLicense> GetDetailsQuery() =>
        context.InternationalLicenses
            .Include(item => item.Driver)
                .ThenInclude(item => item.Person)
            .Include(item => item.License)
                .ThenInclude(item => item.LicenseClass)
            .Include(item => item.Application);
}
