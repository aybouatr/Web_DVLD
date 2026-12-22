using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class TestRepository(DvldDbContext context) : ITestRepository
{
    public Task<List<Test>> GetAllAsync(
        int? testId,
        int? appointmentId,
        int? testTypeId,
        string? nationalNo,
        CancellationToken cancellationToken = default)
    {
        var query = GetDetailsQuery().AsNoTracking();
        if (testId.HasValue)
        {
            query = query.Where(item => item.Id == testId.Value);
        }

        if (appointmentId.HasValue)
        {
            query = query.Where(item => item.TestAppointmentId == appointmentId.Value);
        }

        if (testTypeId.HasValue)
        {
            query = query.Where(item => item.TestAppointment.TestTypeId == testTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(item =>
                item.TestAppointment.Application.ApplicantPerson.NationalNO == nationalNo);
        }

        return query.OrderByDescending(item => item.TestAppointment.AppointmentDate)
            .ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Test?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        GetDetailsQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<TestAppointment?> GetAppointmentAsync(
        int appointmentId,
        CancellationToken cancellationToken = default) =>
        context.TestAppointments
            .Include(item => item.TestType)
            .Include(item => item.Tests)
            .Include(item => item.Application)
                .ThenInclude(application => application.ApplicantPerson)
            .Include(item => item.Application)
                .ThenInclude(application => application.LocalDrivingLicenseApplication)
                    .ThenInclude(localApplication => localApplication!.LicenseClass)
            .Include(item => item.Application)
                .ThenInclude(application => application.RelatedLicense)
                    .ThenInclude(license => license!.LicenseClass)
            .Include(item => item.LocalDrivingLicenseApplication)
            .Include(item => item.RetakeTestApplication)
            .FirstOrDefaultAsync(item => item.Id == appointmentId, cancellationToken);

    public Task<Test?> GetLatestTestAsync(
        int applicationId,
        int testTypeId,
        CancellationToken cancellationToken = default) =>
        context.Tests
            .Include(item => item.TestAppointment)
            .Where(item =>
                item.TestAppointment.ApplicationId == applicationId
                && item.TestAppointment.TestTypeId == testTypeId)
            .OrderByDescending(item => item.TestAppointment.AppointmentDate)
            .ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public void AddTest(Test test) => context.Tests.Add(test);
    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) =>
        ActivityLogRepositoryHelper.SaveChangesAndRecordActivityAsync(
            context, activity, recordId, cancellationToken);

    private IQueryable<Test> GetDetailsQuery() =>
        context.Tests
            .Include(item => item.TestAppointment)
                .ThenInclude(item => item.TestType)
            .Include(item => item.TestAppointment)
                .ThenInclude(item => item.Application)
                    .ThenInclude(application => application.ApplicantPerson)
            .Include(item => item.TestAppointment)
                .ThenInclude(item => item.LocalDrivingLicenseApplication)
                    .ThenInclude(localApplication => localApplication!.LicenseClass)
            .Include(item => item.TestAppointment)
                .ThenInclude(item => item.Application)
                    .ThenInclude(application => application.RelatedLicense)
                        .ThenInclude(license => license!.LicenseClass);
}
