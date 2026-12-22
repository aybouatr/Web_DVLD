using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class LocalLicenseApplicationServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 2, 12, 30, 0, TimeSpan.Zero);
    private readonly LocalLicenseApplicationTestRepository _repository = new();
    private readonly LocalLicenseApplicationService _service;

    public LocalLicenseApplicationServiceTests() =>
        _service = new LocalLicenseApplicationService(_repository, new TestClock());

    [Fact]
    public async Task Create_SavesNewApplicationWithCombinedFeesAndAudit()
    {
        var result = await _service.CreateAsync(
            new LocalLicenseApplicationRequest { ApplicantPersonId = 1, LicenseClassId = 1 },
            actingUserId: 7);

        Assert.Equal(1, result.ApplicationNumber);
        Assert.Equal(1, result.ApplicationTypeId);
        Assert.Equal(ApplicationStatus.New, result.Status);
        Assert.Equal(20m, result.PaidFees);
        Assert.Equal("New local driving license", result.ApplicationTypeTitle);
        Assert.Equal(1, _repository.SaveCount);

        var activity = Assert.Single(_repository.Activities);
        Assert.Equal("LocalLicenseApplications.Create", activity.Action);
        Assert.Equal(1, activity.RecordId);
        Assert.Equal(7, activity.UserId);
        Assert.Equal(Now.UtcDateTime, activity.OccurredAt);
    }

    [Fact]
    public async Task Create_RejectsApplicantBelowMinimumAge()
    {
        _repository.People[0].DateOfBirth = new DateTime(2010, 1, 3);
        _repository.LicenseClasses[0].MinimumAllowedAge = 21;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(
            new LocalLicenseApplicationRequest { ApplicantPersonId = 1, LicenseClassId = 1 },
            actingUserId: 7));

        Assert.Empty(_repository.LocalApplications);
        Assert.Empty(_repository.Activities);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task Create_RejectsExistingLicenseInRequestedClass()
    {
        _repository.LicensedClasses.Add((1, 1));

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(
            new LocalLicenseApplicationRequest { ApplicantPersonId = 1, LicenseClassId = 1 },
            actingUserId: 7));

        Assert.Empty(_repository.LocalApplications);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task Create_RejectsAnotherUnfinishedApplicationForPerson()
    {
        _repository.LocalApplications.Add(CreateExistingApplication(1, ApplicationStatus.New));

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(
            new LocalLicenseApplicationRequest { ApplicantPersonId = 1, LicenseClassId = 1 },
            actingUserId: 7));

        Assert.Single(_repository.LocalApplications);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task GetAll_TrimsNationalNumberAndAppliesStatusFilter()
    {
        _repository.LocalApplications.Add(CreateExistingApplication(1, ApplicationStatus.New));
        _repository.LocalApplications.Add(CreateExistingApplication(2, ApplicationStatus.Canceled));

        var results = await _service.GetAllAsync(
            applicationNumber: null,
            nationalNo: " N-1 ",
            status: ApplicationStatus.New,
            actingUserId: 7);

        var result = Assert.Single(results);
        Assert.Equal(1, result.ApplicationNumber);
        Assert.Equal("N-1", result.ApplicantNationalNo);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task Update_RecalculatesFeesWhenLicenseClassChanges()
    {
        var existing = CreateExistingApplication(1, ApplicationStatus.New);
        _repository.LocalApplications.Add(existing);

        var result = await _service.UpdateAsync(
            applicationNumber: 1,
            new LocalLicenseApplicationRequest { ApplicantPersonId = 1, LicenseClassId = 2 },
            actingUserId: 8);

        Assert.Equal(35m, result.PaidFees);
        Assert.Equal(2, result.LicenseClassId);
        Assert.Equal(1, _repository.SaveCount);
        var activity = Assert.Single(_repository.Activities);
        Assert.Equal("LocalLicenseApplications.Update", activity.Action);
        Assert.Equal(8, activity.UserId);
    }

    [Fact]
    public async Task Cancel_MarksNewApplicationCanceledAndRecordsActivity()
    {
        var existing = CreateExistingApplication(1, ApplicationStatus.New);
        _repository.LocalApplications.Add(existing);

        await _service.CancelAsync(applicationNumber: 1, actingUserId: 9);

        Assert.Equal(ApplicationStatus.Canceled, existing.Application.Status);
        Assert.Equal(Now.UtcDateTime, DateTime.SpecifyKind(
            existing.Application.LastStatusDate,
            DateTimeKind.Utc));
        Assert.Equal(1, _repository.SaveCount);
        var activity = Assert.Single(_repository.Activities);
        Assert.Equal("LocalLicenseApplications.Cancel", activity.Action);
        Assert.Equal(1, activity.RecordId);
        Assert.Equal(9, activity.UserId);
    }

    private static LocalDrivingLicenseApplication CreateExistingApplication(
        int applicationNumber,
        ApplicationStatus status)
    {
        var person = new Person
        {
            Id = 1,
            NationalNO = "N-1",
            FirstName = "Test",
            LastName = "Applicant",
            DateOfBirth = new DateTime(2000, 1, 1)
        };
        var licenseClass = new LicenseClass
        {
            Id = 1,
            Name = "Class 1",
            MinimumAllowedAge = 18,
            Fees = 15m
        };
        var applicationType = new ApplicationType { Id = 1, Title = "New local driving license", Fees = 5m };
        var application = new Application
        {
            Id = applicationNumber,
            ApplicantPersonId = person.Id,
            ApplicantPerson = person,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            CreatedByUserId = 1,
            ApplicationDate = Now.UtcDateTime,
            LastStatusDate = Now.UtcDateTime,
            Status = status,
            PaidFees = 20m
        };

        return new LocalDrivingLicenseApplication
        {
            Id = applicationNumber,
            ApplicationId = applicationNumber,
            Application = application,
            LicenseClassId = licenseClass.Id,
            LicenseClass = licenseClass
        };
    }

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class LocalLicenseApplicationTestRepository : ILocalLicenseApplicationRepository
    {
        public List<Person> People { get; } =
        [
            new()
            {
                Id = 1,
                NationalNO = "N-1",
                FirstName = "Test",
                LastName = "Applicant",
                DateOfBirth = new DateTime(2000, 1, 1)
            }
        ];

        public List<LicenseClass> LicenseClasses { get; } =
        [
            new() { Id = 1, Name = "Class 1", MinimumAllowedAge = 18, Fees = 15m },
            new() { Id = 2, Name = "Class 2", MinimumAllowedAge = 18, Fees = 30m }
        ];

        public List<LocalDrivingLicenseApplication> LocalApplications { get; } = new();
        public List<ActivityLog> Activities { get; } = new();
        public HashSet<(int PersonId, int LicenseClassId)> LicensedClasses { get; } = new();
        public int SaveCount { get; private set; }

        public Task<List<LocalDrivingLicenseApplication>> GetAllAsync(
            int? applicationNumber,
            string? nationalNo,
            ApplicationStatus? status,
            CancellationToken cancellationToken = default)
        {
            var applications = LocalApplications.AsEnumerable();
            if (applicationNumber.HasValue)
            {
                applications = applications.Where(
                    application => application.ApplicationId == applicationNumber.Value);
            }

            if (nationalNo is not null)
            {
                applications = applications.Where(
                    application => application.Application.ApplicantPerson.NationalNO == nationalNo);
            }

            if (status.HasValue)
            {
                applications = applications.Where(
                    application => application.Application.Status == status.Value);
            }

            return Task.FromResult(applications.ToList());
        }

        public Task<LocalDrivingLicenseApplication?> GetByApplicationNumberAsync(
            int applicationNumber,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(LocalApplications.SingleOrDefault(
                application => application.ApplicationId == applicationNumber));

        public Task<Person?> GetPersonByIdAsync(int personId, CancellationToken cancellationToken = default) =>
            Task.FromResult(People.SingleOrDefault(person => person.Id == personId));

        public Task<LicenseClass?> GetLicenseClassByIdAsync(
            int licenseClassId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(LicenseClasses.SingleOrDefault(
                licenseClass => licenseClass.Id == licenseClassId));

        public Task<ApplicationType?> GetApplicationTypeByIdAsync(
            int applicationTypeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(applicationTypeId == 1
                ? new ApplicationType { Id = 1, Title = "New local driving license", Fees = 5m }
                : null);

        public Task<bool> HasLicenseForClassAsync(
            int personId,
            int licenseClassId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(LicensedClasses.Contains((personId, licenseClassId)));

        public Task<bool> HasUnfinishedApplicationAsync(
            int personId,
            int applicationTypeId,
            int? excludedApplicationNumber,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(LocalApplications.Any(application =>
                application.Application.ApplicantPersonId == personId
                && application.Application.ApplicationTypeId == applicationTypeId
                && application.Application.Status == ApplicationStatus.New
                && application.ApplicationId != excludedApplicationNumber));

        public void Add(LocalDrivingLicenseApplication application)
        {
            application.Id = LocalApplications.Count + 1;
            application.ApplicationId = LocalApplications.Count + 1;
            application.Application.Id = application.ApplicationId;
            LocalApplications.Add(application);
        }

        public void AddActivity(ActivityLog activity) => Activities.Add(activity);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(++SaveCount);

        public Task<int> SaveChangesAndRecordActivityAsync(
            LocalDrivingLicenseApplication application,
            ActivityLog activity,
            CancellationToken cancellationToken = default)
        {
            activity.RecordId = application.ApplicationId;
            AddActivity(activity);
            return Task.FromResult(++SaveCount);
        }
    }
}
