using DVLD.Data.Context;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class LicenseRepository : ILicenseRepository
{
    private static readonly int[] RequiredTestTypeIds = [1, 2, 3];
    private readonly DvldDbContext _context;

    public LicenseRepository(DvldDbContext context)
    {
        _context = context;
    }

    public Task<List<License>> GetAllAsync(
        int? licenseNumber,
        string? nationalNo,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Licenses
            .AsNoTracking()
            .Include(license => license.Driver)
                .ThenInclude(driver => driver.Person)
            .Include(license => license.LicenseClass)
            .AsQueryable();

        if (licenseNumber.HasValue)
        {
            query = query.Where(license => license.Id == licenseNumber.Value);
        }

        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(license => license.Driver.Person.NationalNO == nationalNo);
        }

        return query
            .OrderByDescending(license => license.IssueDate)
            .ThenBy(license => license.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<License?> GetByIdAsync(int licenseNumber, CancellationToken cancellationToken = default) =>
        _context.Licenses
            .Include(license => license.Driver)
                .ThenInclude(driver => driver.Person)
            .Include(license => license.LicenseClass)
            .FirstOrDefaultAsync(license => license.Id == licenseNumber, cancellationToken);

    public Task<Application?> GetApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default) =>
        _context.Applications
            .Include(application => application.ApplicantPerson)
            .Include(application => application.ApplicationType)
            .Include(application => application.RelatedLicense)
                .ThenInclude(license => license!.Driver)
                    .ThenInclude(driver => driver.Person)
            .Include(application => application.RelatedLicense)
                .ThenInclude(license => license!.LicenseClass)
            .FirstOrDefaultAsync(application => application.Id == applicationNumber, cancellationToken);

    public Task<ApplicationType?> GetApplicationTypeAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _context.ApplicationTypes.FirstOrDefaultAsync(type => type.Id == id, cancellationToken);

    public Task<LocalDrivingLicenseApplication?> GetLocalApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default) =>
        _context.LocalDrivingLicenseApplications
            .Include(localApplication => localApplication.Application)
                .ThenInclude(application => application.ApplicantPerson)
            .Include(localApplication => localApplication.Application)
                .ThenInclude(application => application.ApplicationType)
            .Include(localApplication => localApplication.LicenseClass)
            .FirstOrDefaultAsync(
                localApplication => localApplication.ApplicationId == applicationNumber,
                cancellationToken);

    public Task<Driver?> GetDriverByPersonIdAsync(
        int personId,
        CancellationToken cancellationToken = default) =>
        _context.Drivers
            .Include(driver => driver.Person)
            .FirstOrDefaultAsync(driver => driver.PersonId == personId, cancellationToken);

    public Task<bool> HasLicenseForClassAsync(
        int personId,
        int licenseClassId,
        CancellationToken cancellationToken = default) =>
        _context.Licenses.AnyAsync(
            license => license.Driver.PersonId == personId && license.LicenseClassId == licenseClassId,
            cancellationToken);

    public Task<bool> HasUnfinishedApplicationAsync(
        int personId,
        int applicationTypeId,
        CancellationToken cancellationToken = default) =>
        _context.Applications.AnyAsync(
            application => application.ApplicantPersonId == personId
                && application.ApplicationTypeId == applicationTypeId
                && application.Status == ApplicationStatus.New,
            cancellationToken);

    public Task<bool> HasActiveDetentionAsync(
        int licenseNumber,
        CancellationToken cancellationToken = default) =>
        _context.DetainedLicenses.AnyAsync(
            detention => detention.LicenseId == licenseNumber && !detention.IsReleased,
            cancellationToken);

    public async Task<bool> HasPassedVisionTestAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default)
    {
        var result = await _context.Tests
            .Where(test => test.TestAppointment.ApplicationId == applicationNumber
                && test.TestAppointment.TestTypeId == 1)
            .OrderByDescending(test => test.TestAppointment.AppointmentDate)
            .ThenByDescending(test => test.Id)
            .Select(test => (bool?)test.Result)
            .FirstOrDefaultAsync(cancellationToken);
        return result == true;
    }

    public void AddApplication(Application application) => _context.Applications.Add(application);

    public async Task<bool> HasPassedRequiredTestsInSequenceAsync(
        int localApplicationId,
        CancellationToken cancellationToken = default)
    {
        var attempts = await (
            from test in _context.Tests
            join appointment in _context.TestAppointments
                on test.TestAppointmentId equals appointment.Id
            where appointment.LocalDrivingLicenseApplicationId == localApplicationId
                && RequiredTestTypeIds.Contains(appointment.TestTypeId)
            orderby appointment.AppointmentDate, test.Id
            select new
            {
                appointment.TestTypeId,
                appointment.AppointmentDate,
                test.Result,
                test.Id
            }).ToListAsync(cancellationToken);

        var latestAttempts = attempts
            .GroupBy(attempt => attempt.TestTypeId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(attempt => attempt.AppointmentDate)
                    .ThenByDescending(attempt => attempt.Id)
                    .First());

        if (RequiredTestTypeIds.Any(testTypeId =>
                !latestAttempts.TryGetValue(testTypeId, out var attempt) || !attempt.Result))
        {
            return false;
        }

        var visionDate = latestAttempts[1].AppointmentDate;
        var theoryDate = latestAttempts[2].AppointmentDate;
        var practicalDate = latestAttempts[3].AppointmentDate;
        return visionDate <= theoryDate && theoryDate <= practicalDate;
    }

    public void AddDriver(Driver driver) => _context.Drivers.Add(driver);

    public void AddLicense(License license) => _context.Licenses.Add(license);

    public void AddActivity(ActivityLog activity) => _context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    public async Task<int> SaveChangesAndRecordActivityAsync(
        License license,
        ActivityLog activity,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var changes = await _context.SaveChangesAsync(cancellationToken);
        activity.RecordId = license.Id;
        AddActivity(activity);
        changes += await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changes;
    }

    public async Task<int> SaveApplicationAndRecordActivityAsync(
        Application application,
        ActivityLog activity,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var changes = await _context.SaveChangesAsync(cancellationToken);
        activity.RecordId = application.Id;
        AddActivity(activity);
        changes += await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changes;
    }
}