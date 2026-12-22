using DVLD.Data.Context;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class TestAppointmentRepository(DvldDbContext context) : ITestAppointmentRepository
{
    public Task<List<TestAppointment>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        int? testTypeId,
        bool? isLocked,
        CancellationToken cancellationToken = default)
    {
        var query = context.TestAppointments.AsNoTracking()
            .Include(item => item.TestType)
            .Include(item => item.Tests)
            .Include(item => item.Application)
                .ThenInclude(application => application.ApplicantPerson)
            .Include(item => item.LocalDrivingLicenseApplication)
                .ThenInclude(localApplication => localApplication!.LicenseClass)
            .Include(item => item.Application)
                .ThenInclude(application => application.RelatedLicense)
                    .ThenInclude(license => license!.LicenseClass)
            .AsQueryable();
        if (applicationNumber.HasValue)
        {
            query = query.Where(item => item.ApplicationId == applicationNumber.Value);
        }

        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(item => item.Application.ApplicantPerson.NationalNO == nationalNo);
        }

        if (testTypeId.HasValue)
        {
            query = query.Where(item => item.TestTypeId == testTypeId.Value);
        }

        if (isLocked.HasValue)
        {
            query = query.Where(item => item.IsLocked == isLocked.Value);
        }

        return query.OrderByDescending(item => item.AppointmentDate)
            .ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<TestAppointment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        GetDetailsQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<LocalDrivingLicenseApplication?> GetLocalApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default) =>
        context.LocalDrivingLicenseApplications
            .Include(item => item.Application)
                .ThenInclude(item => item.ApplicantPerson)
            .Include(item => item.Application)
                .ThenInclude(item => item.ApplicationType)
            .Include(item => item.LicenseClass)
            .FirstOrDefaultAsync(item => item.ApplicationId == applicationNumber, cancellationToken);

    public Task<Application?> GetApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default) =>
        context.Applications
            .Include(application => application.ApplicantPerson)
            .Include(application => application.LocalDrivingLicenseApplication)
                .ThenInclude(localApplication => localApplication!.LicenseClass)
            .Include(application => application.RelatedLicense)
                .ThenInclude(license => license!.LicenseClass)
            .FirstOrDefaultAsync(application => application.Id == applicationNumber, cancellationToken);

    public Task<ApplicationType?> GetApplicationTypeAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        context.ApplicationTypes.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<bool> HasRequiredVerifiedDocumentsAsync(
        int personId,
        CancellationToken cancellationToken = default)
    {
        var verifiedTypes = await context.PersonDocuments
            .Where(document => document.PersonId == personId
                && document.ReviewStatus == DocumentReviewStatus.Verified)
            .Select(document => document.DocumentType)
            .Distinct()
            .ToListAsync(cancellationToken);

        return verifiedTypes.Any(type =>
                type is PersonDocumentType.NationalIdentity or PersonDocumentType.Passport)
            && verifiedTypes.Contains(PersonDocumentType.TrainingCertificate);
    }

    public Task<bool> HasPendingAppointmentAsync(
        int applicationId,
        int testTypeId,
        CancellationToken cancellationToken = default) =>
        context.TestAppointments.AnyAsync(
            item => item.ApplicationId == applicationId
                && item.TestTypeId == testTypeId
                && !item.Tests.Any(),
            cancellationToken);

    public Task<Test?> GetLatestTestAsync(
        int applicationId,
        int testTypeId,
        CancellationToken cancellationToken = default) =>
        context.Tests
            .Include(test => test.TestAppointment)
            .Where(test =>
                test.TestAppointment.ApplicationId == applicationId
                && test.TestAppointment.TestTypeId == testTypeId)
            .OrderByDescending(test => test.TestAppointment.AppointmentDate)
            .ThenByDescending(test => test.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public void AddApplication(Application application) => context.Applications.Add(application);
    public void AddAppointment(TestAppointment appointment) => context.TestAppointments.Add(appointment);
    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) =>
        ActivityLogRepositoryHelper.SaveChangesAndRecordActivityAsync(
            context, activity, recordId, cancellationToken);

    private IQueryable<TestAppointment> GetDetailsQuery() =>
        context.TestAppointments
            .Include(item => item.TestType)
            .Include(item => item.Tests)
            .Include(item => item.Application)
                .ThenInclude(application => application.ApplicantPerson)
            .Include(item => item.LocalDrivingLicenseApplication)
                .ThenInclude(localApplication => localApplication!.LicenseClass)
            .Include(item => item.Application)
                .ThenInclude(application => application.RelatedLicense)
                    .ThenInclude(license => license!.LicenseClass)
            .Include(item => item.RetakeTestApplication);
}
