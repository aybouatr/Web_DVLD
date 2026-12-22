using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class RemainingFeatureServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AppointmentBooking_RequiresThePreviousTestToPass()
    {
        var appointments = new AppointmentRepositoryStub();
        var service = new TestAppointmentService(
            appointments,
            new TestTypeRepositoryStub(),
            new TestClock());

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(
            new TestAppointmentRequest
            {
                ApplicationNumber = appointments.LocalApplication.ApplicationId,
                TestTypeId = 2,
                AppointmentDate = Now.AddDays(1)
            },
            actingUserId: 7));

        Assert.Null(appointments.AddedAppointment);
    }

    [Fact]
    public async Task AppointmentBooking_RejectsDatesBeforeEarlierTests()
    {
        var appointments = new AppointmentRepositoryStub();
        appointments.LatestTests[1] = new Test
        {
            Id = 51,
            Result = true,
            TestAppointment = new TestAppointment
            {
                AppointmentDate = new DateTime(2030, 1, 3)
            }
        };
        var service = new TestAppointmentService(
            appointments,
            new TestTypeRepositoryStub(),
            new TestClock());

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(
            new TestAppointmentRequest
            {
                ApplicationNumber = appointments.LocalApplication.ApplicationId,
                TestTypeId = 2,
                AppointmentDate = Now.AddDays(1)
            },
            actingUserId: 7));

        Assert.Null(appointments.AddedAppointment);
    }

    [Fact]
    public async Task FailedTestRetake_StoresServiceAndTestFeesSeparately()
    {
        var appointments = new AppointmentRepositoryStub();
        appointments.LatestTests[1] = new Test { Id = 51, Result = false };
        var service = new TestAppointmentService(
            appointments,
            new TestTypeRepositoryStub(),
            new TestClock());

        var response = await service.CreateAsync(
            new TestAppointmentRequest
            {
                ApplicationNumber = appointments.LocalApplication.ApplicationId,
                TestTypeId = 1,
                FailedTestId = 51,
                AppointmentDate = Now.AddDays(1)
            },
            actingUserId: 7);

        Assert.Equal(10m, appointments.AddedAppointment!.PaidFees);
        Assert.Equal(5m, appointments.AddedApplication!.PaidFees);
        Assert.Equal(101, response.RetakeApplicationNumber);
        Assert.Equal(201, response.Id);
        Assert.Equal("Test Applicant", response.ApplicantName);
        Assert.Equal(201, Assert.Single(appointments.Activities).RecordId);
    }

    [Fact]
    public async Task InternationalLicenseIssue_RequiresConfiguredValidity()
    {
        var repository = new InternationalLicenseRepositoryStub();
        var service = new InternationalLicenseService(repository, new TestClock());

        await Assert.ThrowsAsync<ConflictException>(() => service.IssueAsync(
            new InternationalLicenseRequest { LicenseId = 22 },
            actingUserId: 7));

        Assert.Equal(0, repository.AddedLicenseCount);
    }

    [Fact]
    public async Task InternationalLicenseIssue_UsesConfiguredValidityAndApplicationFee()
    {
        var repository = new InternationalLicenseRepositoryStub
        {
            Settings = new InternationalLicenseSetting { Id = 1, ValidityYears = 3 },
            DomesticLicense = CreateDomesticLicense(),
            InternationalApplicationType = new ApplicationType
            {
                Id = 6,
                Title = "International license",
                Fees = 20m
            }
        };
        var service = new InternationalLicenseService(repository, new TestClock());

        var response = await service.IssueAsync(
            new InternationalLicenseRequest { LicenseId = 22 },
            actingUserId: 7);

        Assert.Equal(new DateTimeOffset(2033, 1, 1, 12, 0, 0, TimeSpan.Zero), response.ExpirationDate);
        Assert.Equal(6, repository.AddedApplication!.ApplicationTypeId);
        Assert.Equal(20m, repository.AddedApplication.PaidFees);
        Assert.Equal(ApplicationStatus.Completed, repository.AddedApplication.Status);
        Assert.Equal(200, response.Id);
        Assert.Equal(200, Assert.Single(repository.Activities).RecordId);
    }

    [Fact]
    public async Task DetentionRelease_CreatesPaidReleaseApplicationAndAudit()
    {
        var repository = new DetentionRepositoryStub();
        var service = new DetentionService(repository, new TestClock());

        await service.ReleaseAsync(repository.Detention.Id, actingUserId: 7);

        Assert.True(repository.Detention.IsReleased);
        Assert.Equal(101, repository.Detention.ReleaseApplicationId);
        Assert.Equal(105m, repository.AddedApplication!.PaidFees);
        Assert.Equal(ApplicationStatus.Completed, repository.AddedApplication.Status);
        Assert.Equal(repository.Detention.Id, Assert.Single(repository.Activities).RecordId);
    }

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class AppointmentRepositoryStub : ITestAppointmentRepository
    {
        public LocalDrivingLicenseApplication LocalApplication { get; } = CreateLocalApplication();
        public Dictionary<int, Test> LatestTests { get; } = new();
        public TestAppointment? AddedAppointment { get; private set; }
        public Application? AddedApplication { get; private set; }
        public List<ActivityLog> Activities { get; } = new();

        public Task<List<TestAppointment>> GetAllAsync(
            int? applicationNumber,
            string? nationalNo,
            int? testTypeId,
            bool? isLocked,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<TestAppointment>());

        public Task<TestAppointment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<TestAppointment?>(null);

        public Task<LocalDrivingLicenseApplication?> GetLocalApplicationAsync(
            int applicationNumber,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<LocalDrivingLicenseApplication?>(
                applicationNumber == LocalApplication.ApplicationId ? LocalApplication : null);

        public Task<Application?> GetApplicationAsync(
            int applicationNumber,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                applicationNumber == LocalApplication.ApplicationId ? LocalApplication.Application : null);

        public Task<ApplicationType?> GetApplicationTypeAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ApplicationType?>(id == 7
                ? new ApplicationType { Id = 7, Title = "Retake", Fees = 5m }
                : null);

        public Task<bool> HasPendingAppointmentAsync(
            int applicationId,
            int testTypeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<bool> HasRequiredVerifiedDocumentsAsync(
            int personId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<Test?> GetLatestTestAsync(
            int applicationId,
            int testTypeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(LatestTests.GetValueOrDefault(testTypeId));

        public void AddApplication(Application application)
        {
            application.Id = 101;
            AddedApplication = application;
        }

        public void AddAppointment(TestAppointment appointment)
        {
            appointment.Id = 201;
            AddedAppointment = appointment;
        }

        public void AddActivity(ActivityLog activity) => Activities.Add(activity);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(1);

        public Task<int> SaveChangesAndRecordActivityAsync(
            ActivityLog activity,
            Func<int?> recordId,
            CancellationToken cancellationToken = default)
        {
            activity.RecordId = recordId();
            Activities.Add(activity);
            if (AddedAppointment?.RetakeTestApplication is { } retakeApplication)
            {
                AddedAppointment.RetakeTestApplicationId = retakeApplication.Id;
            }

            return Task.FromResult(1);
        }
    }

    private sealed class TestTypeRepositoryStub : ITestTypeRepository
    {
        public Task<List<TestType>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<TestType>());

        public Task<TestType?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<TestType?>(id is >= 1 and <= 3
                ? new TestType { Id = id, Title = $"Type {id}", Fees = id == 1 ? 10m : 20m }
                : null);

        public Task<List<TestTypeClassFee>> GetClassFeesAsync(
            int testTypeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<TestTypeClassFee>());

        public Task<TestTypeClassFee?> GetClassFeeAsync(
            int testTypeId,
            int licenseClassId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<TestTypeClassFee?>(null);

        public Task<bool> LicenseClassExistsAsync(
            int licenseClassId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(licenseClassId == 3);

        public void AddClassFee(TestTypeClassFee fee) { }
        public void AddActivity(ActivityLog activity) { }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task<int> SaveChangesAndRecordActivityAsync(
            ActivityLog activity,
            Func<int?> recordId,
            CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private sealed class InternationalLicenseRepositoryStub : IInternationalLicenseRepository
    {
        public int AddedLicenseCount { get; private set; }
        public InternationalLicenseSetting? Settings { get; init; }
        public License? DomesticLicense { get; init; }
        public ApplicationType? InternationalApplicationType { get; init; }
        public Application? AddedApplication { get; private set; }
        public InternationalLicense? AddedLicense { get; private set; }
        public List<ActivityLog> Activities { get; } = new();

        public Task<List<InternationalLicense>> GetAllAsync(
            int? internationalLicenseId,
            string? nationalNo,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<InternationalLicense>());

        public Task<InternationalLicense?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<InternationalLicense?>(null);

        public Task<License?> GetDomesticLicenseAsync(int licenseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(DomesticLicense?.Id == licenseId ? DomesticLicense : null);

        public Task<ApplicationType?> GetApplicationTypeAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(InternationalApplicationType?.Id == id ? InternationalApplicationType : null);

        public Task<InternationalLicenseSetting?> GetSettingsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<InternationalLicenseSetting?>(Settings ?? new InternationalLicenseSetting { Id = 1 });

        public Task<bool> HasActiveDetentionAsync(int licenseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<bool> HasActiveInternationalLicenseAsync(
            int driverId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public void AddInternationalLicense(InternationalLicense license)
        {
            license.Id = 200;
            license.ApplicationId = AddedApplication?.Id ?? 0;
            license.DriverId = license.Driver.Id;
            license.LicenseId = license.License.Id;
            AddedLicense = license;
            AddedLicenseCount++;
        }

        public void AddApplication(Application application)
        {
            application.Id = 100;
            AddedApplication = application;
        }

        public void AddActivity(ActivityLog activity) => Activities.Add(activity);
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task<int> SaveChangesAndRecordActivityAsync(
            ActivityLog activity,
            Func<int?> recordId,
            CancellationToken cancellationToken = default)
        {
            activity.RecordId = recordId();
            Activities.Add(activity);
            return Task.FromResult(1);
        }
    }

    private sealed class DetentionRepositoryStub : IDetentionRepository
    {
        public DetainedLicense Detention { get; } = CreateDetention();
        public Application? AddedApplication { get; private set; }
        public List<ActivityLog> Activities { get; } = new();

        public Task<List<DetainedLicense>> GetAllAsync(
            int? licenseId,
            bool? isReleased,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<DetainedLicense>());

        public Task<DetainedLicense?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<DetainedLicense?>(id == Detention.Id ? Detention : null);

        public Task<License?> GetLicenseAsync(int licenseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<License?>(null);

        public Task<ApplicationType?> GetApplicationTypeAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ApplicationType?>(id == 5
                ? new ApplicationType { Id = 5, Title = "Detention release", Fees = 5m }
                : null);

        public Task<bool> HasActiveDetentionAsync(int licenseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public void AddDetention(DetainedLicense detention) { }

        public void AddApplication(Application application)
        {
            application.Id = 101;
            AddedApplication = application;
        }

        public void AddActivity(ActivityLog activity) => Activities.Add(activity);
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        public Task<int> SaveChangesAndRecordActivityAsync(
            ActivityLog activity,
            Func<int?> recordId,
            CancellationToken cancellationToken = default)
        {
            activity.RecordId = recordId();
            Activities.Add(activity);
            return Task.FromResult(1);
        }
    }

    private static LocalDrivingLicenseApplication CreateLocalApplication()
    {
        var person = new Person
        {
            Id = 4,
            NationalNO = "TEST-4",
            FirstName = "Test",
            LastName = "Applicant"
        };
        var applicationType = new ApplicationType
        {
            Id = 1,
            Title = "New local driving license",
            Fees = 5m
        };
        var application = new Application
        {
            Id = 31,
            ApplicantPersonId = person.Id,
            ApplicantPerson = person,
            ApplicationTypeId = applicationType.Id,
            ApplicationType = applicationType,
            Status = ApplicationStatus.New
        };
        var localApplication = new LocalDrivingLicenseApplication
        {
            Id = 11,
            ApplicationId = application.Id,
            LicenseClassId = 3,
            Application = application,
            LicenseClass = new LicenseClass { Id = 3, Name = "Class 3" }
        };
        application.LocalDrivingLicenseApplication = localApplication;
        return localApplication;
    }

    private static DetainedLicense CreateDetention()
    {
        var person = new Person { Id = 4, NationalNO = "TEST-4", FirstName = "Test", LastName = "Applicant" };
        var driver = new Driver { Id = 6, PersonId = person.Id, Person = person };
        var license = new License { Id = 8, DriverId = driver.Id, Driver = driver };
        return new DetainedLicense
        {
            Id = 13,
            LicenseId = license.Id,
            License = license,
            FineFees = 100m,
            IsReleased = false
        };
    }

    private static License CreateDomesticLicense()
    {
        var person = new Person
        {
            Id = 4,
            NationalNO = "TEST-4",
            FirstName = "Test",
            LastName = "Applicant"
        };
        var driver = new Driver { Id = 6, PersonId = person.Id, Person = person };
        return new License
        {
            Id = 22,
            DriverId = driver.Id,
            Driver = driver,
            LicenseClassId = 3,
            LicenseClass = new LicenseClass { Id = 3, Name = "Class 3" },
            ExpirationDate = Now.AddYears(5).UtcDateTime,
            IsActive = true
        };
    }
}
