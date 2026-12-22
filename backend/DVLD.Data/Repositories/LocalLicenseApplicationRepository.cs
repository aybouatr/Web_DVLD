using DVLD.Data.Context;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class LocalLicenseApplicationRepository : ILocalLicenseApplicationRepository
{
    private readonly DvldDbContext _context;

    public LocalLicenseApplicationRepository(DvldDbContext context)
    {
        _context = context;
    }

    public Task<List<LocalDrivingLicenseApplication>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _context.LocalDrivingLicenseApplications
            .AsNoTracking()
            .Include(localApplication => localApplication.Application)
                .ThenInclude(application => application.ApplicationType)
            .Include(localApplication => localApplication.Application)
                .ThenInclude(application => application.ApplicantPerson)
            .Include(localApplication => localApplication.LicenseClass)
            .AsQueryable();

        if (applicationNumber.HasValue)
        {
            query = query.Where(localApplication =>
                localApplication.ApplicationId == applicationNumber.Value);
        }

        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(localApplication =>
                localApplication.Application.ApplicantPerson.NationalNO == nationalNo);
        }

        if (status.HasValue)
        {
            query = query.Where(localApplication =>
                localApplication.Application.Status == status.Value);
        }

        return query
            .OrderByDescending(localApplication => localApplication.Application.ApplicationDate)
            .ThenBy(localApplication => localApplication.ApplicationId)
            .ToListAsync(cancellationToken);
    }

    public Task<LocalDrivingLicenseApplication?> GetByApplicationNumberAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default)
    {
        return _context.LocalDrivingLicenseApplications
            .Include(localApplication => localApplication.Application)
                .ThenInclude(application => application.ApplicationType)
            .Include(localApplication => localApplication.Application)
                .ThenInclude(application => application.ApplicantPerson)
            .Include(localApplication => localApplication.LicenseClass)
            .FirstOrDefaultAsync(
                localApplication => localApplication.ApplicationId == applicationNumber,
                cancellationToken);
    }

    public Task<Person?> GetPersonByIdAsync(int personId, CancellationToken cancellationToken = default) =>
        _context.People.FirstOrDefaultAsync(person => person.Id == personId, cancellationToken);

    public Task<LicenseClass?> GetLicenseClassByIdAsync(int licenseClassId,
        CancellationToken cancellationToken = default) =>
        _context.LicenseClasses.FirstOrDefaultAsync(
            licenseClass => licenseClass.Id == licenseClassId,
            cancellationToken);

    public Task<ApplicationType?> GetApplicationTypeByIdAsync(int applicationTypeId,
        CancellationToken cancellationToken = default) =>
        _context.ApplicationTypes.FirstOrDefaultAsync(
            applicationType => applicationType.Id == applicationTypeId,
            cancellationToken);

    public Task<bool> HasLicenseForClassAsync(int personId, int licenseClassId,
        CancellationToken cancellationToken = default) =>
        _context.Licenses.AnyAsync(
            license => license.Driver.PersonId == personId && license.LicenseClassId == licenseClassId,
            cancellationToken);

    public Task<bool> HasUnfinishedApplicationAsync(
        int personId,
        int applicationTypeId,
        int? excludedApplicationNumber,
        CancellationToken cancellationToken = default) =>
        _context.Applications.AnyAsync(application =>
            application.ApplicantPersonId == personId
            && application.ApplicationTypeId == applicationTypeId
            && application.Status == ApplicationStatus.New
            && (!excludedApplicationNumber.HasValue
                || application.Id != excludedApplicationNumber.Value),
            cancellationToken);

    public void Add(LocalDrivingLicenseApplication application) =>
        _context.LocalDrivingLicenseApplications.Add(application);

    public void AddActivity(ActivityLog activity) => _context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    public async Task<int> SaveChangesAndRecordActivityAsync(
        LocalDrivingLicenseApplication application,
        ActivityLog activity,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var changes = await _context.SaveChangesAsync(cancellationToken);
        activity.RecordId = application.ApplicationId;
        AddActivity(activity);
        changes += await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changes;
    }
}
