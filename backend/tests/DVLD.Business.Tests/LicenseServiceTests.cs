using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class LicenseServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 2, 12, 30, 0, TimeSpan.Zero);
    private readonly LicenseTestRepository _repository = new();
    private readonly LicenseService _service;

    public LicenseServiceTests() => _service = new LicenseService(_repository, new TestClock());

    [Fact]
    public async Task Issue_AfterRequiredTests_CreatesDriverLicenseAndAudit()
    {
        var result = await _service.IssueAsync(
            applicationNumber: 23,
            new IssueLicenseRequest { Notes = "  Initial issue  " },
            actingUserId: 7);

        Assert.Equal(55, result.LicenseNumber);
        Assert.Equal(1, result.DriverId);
        Assert.Equal(23, result.ApplicationNumber);
        Assert.Equal("N-1", result.ApplicantNationalNo);
        Assert.Equal("Test Applicant", result.ApplicantName);
        Assert.Equal(new DateOnly(2000, 1, 1), result.ApplicantDateOfBirth);
        Assert.Equal(new DateTimeOffset(2040, 1, 2, 12, 30, 0, TimeSpan.Zero), result.ExpirationDate);
        Assert.Equal("Initial issue", result.Notes);
        Assert.Equal(LicenseIssueReason.New, result.IssueReason);
        Assert.Equal(ApplicationStatus.Completed, _repository.LocalApplication.Application.Status);
        Assert.Single(_repository.AddedDrivers);
        Assert.Equal(1, _repository.SaveCount);

        var activity = Assert.Single(_repository.Activities);
        Assert.Equal("Licenses.Issue", activity.Action);
        Assert.Equal(55, activity.RecordId);
        Assert.Equal(7, activity.UserId);
        Assert.Equal(Now.UtcDateTime, activity.OccurredAt);
    }

    [Fact]
    public async Task Issue_RejectsApplicationWithoutAllTestsPassing()
    {
        _repository.PassedRequiredTestsInSequence = false;

        await Assert.ThrowsAsync<ConflictException>(() => _service.IssueAsync(
            applicationNumber: 23,
            new IssueLicenseRequest(),
            actingUserId: 7));

        Assert.Equal(ApplicationStatus.New, _repository.LocalApplication.Application.Status);
        Assert.Empty(_repository.AddedDrivers);
        Assert.Empty(_repository.Licenses);
        Assert.Empty(_repository.Activities);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task Issue_ReusesExistingDriverForAnotherClass()
    {
        _repository.ExistingDriver = new Driver
        {
            Id = 9,
            PersonId = 1,
            CreatedByUserId = 7,
            CreatedDate = Now.UtcDateTime,
            Person = _repository.LocalApplication.Application.ApplicantPerson
        };
        _repository.LocalApplication.LicenseClassId = 4;
        _repository.LocalApplication.LicenseClass = new LicenseClass
        {
            Id = 4,
            Name = "Class 4",
            DefaultValidityLength = 10,
            Fees = 200m
        };

        var result = await _service.IssueAsync(
            applicationNumber: 23,
            new IssueLicenseRequest(),
            actingUserId: 7);

        Assert.Equal(9, result.DriverId);
        Assert.Empty(_repository.AddedDrivers);
    }

    [Fact]
    public async Task CreateRenewalApplication_RequiresSurrenderAndCreatesVisionTestApplication()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateRenewalApplicationAsync(
            40,
            new RenewLicenseRequest(),
            actingUserId: 7));

        var application = await _service.CreateRenewalApplicationAsync(
            40,
            new RenewLicenseRequest { LicenseSurrendered = true },
            actingUserId: 7);

        Assert.Equal(2, application.ApplicationTypeId);
        Assert.Equal(10m, application.PaidFees);
        Assert.Equal(40, application.RelatedLicenseId);
        Assert.Equal(ApplicationStatus.New, application.Status);
        Assert.Equal(7, _repository.Applications.Single().CreatedByUserId);
    }

    [Fact]
    public async Task IssueRenewal_AfterPassedVision_DeactivatesOldLicenseAndCreatesRenewedLicense()
    {
        var renewal = _repository.CreateRenewalApplication();

        var result = await _service.IssueRenewalAsync(
            renewal.Id,
            new IssueLicenseRequest { Notes = "Renewed" },
            actingUserId: 7);

        Assert.Equal(LicenseIssueReason.Renewal, result.IssueReason);
        Assert.Equal(2040, result.ExpirationDate.Year);
        Assert.Equal("Renewed", result.Notes);
        Assert.False(_repository.OriginalLicense.IsActive);
        Assert.Equal(ApplicationStatus.Completed, renewal.Status);
        Assert.Contains(_repository.Activities, activity => activity.Action == "Licenses.Renewal");
    }

    [Fact]
    public async Task IssueRenewal_RequiresPassedVisionTest()
    {
        var renewal = _repository.CreateRenewalApplication();
        _repository.PassedVisionTest = false;

        await Assert.ThrowsAsync<ConflictException>(() => _service.IssueRenewalAsync(
            renewal.Id,
            new IssueLicenseRequest(),
            actingUserId: 7));

        Assert.True(_repository.OriginalLicense.IsActive);
        Assert.Equal(ApplicationStatus.New, renewal.Status);
        Assert.Empty(_repository.Licenses);
    }

    [Fact]
    public async Task ReplaceLost_RejectsDetainedLicenseAndPreservesExpiry()
    {
        _repository.OriginalLicense.ExpirationDate = new DateTime(2040, 1, 2);
        _repository.IsDetained = true;
        await Assert.ThrowsAsync<ConflictException>(() => _service.ReplaceAsync(
            40,
            new ReplaceLicenseRequest { Reason = "Lost" },
            actingUserId: 7));
        Assert.Empty(_repository.Licenses);

        _repository.IsDetained = false;
        var result = await _service.ReplaceAsync(
            40,
            new ReplaceLicenseRequest { Reason = "Lost", Notes = "Replacement copy" },
            actingUserId: 7);

        Assert.Equal(LicenseIssueReason.ReplacementForLost, result.IssueReason);
        Assert.Equal(_repository.OriginalLicense.ExpirationDate.Year, result.ExpirationDate.Year);
        Assert.Equal(20m, _repository.Applications.Single().PaidFees);
        Assert.False(_repository.OriginalLicense.IsActive);
    }

    [Fact]
    public async Task ReplaceDamaged_RequiresSurrender()
    {
        _repository.OriginalLicense.ExpirationDate = new DateTime(2040, 1, 2);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ReplaceAsync(
            40,
            new ReplaceLicenseRequest { Reason = "Damaged" },
            actingUserId: 7));

        var result = await _service.ReplaceAsync(
            40,
            new ReplaceLicenseRequest { Reason = "Damaged", LicenseSurrendered = true },
            actingUserId: 7);
        Assert.Equal(LicenseIssueReason.ReplacementForDamaged, result.IssueReason);
    }

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class LicenseTestRepository : ILicenseRepository
    {
        public LocalDrivingLicenseApplication LocalApplication { get; } = CreateLocalApplication();
        public License OriginalLicense { get; } = CreateOriginalLicense();
        public Driver? ExistingDriver { get; set; }
        public bool PassedRequiredTestsInSequence { get; set; } = true;
        public bool PassedVisionTest { get; set; } = true;
        public bool IsDetained { get; set; }
        public List<Driver> AddedDrivers { get; } = new();
        public List<License> Licenses { get; } = new();
        public List<Application> Applications { get; } = new();
        public List<ActivityLog> Activities { get; } = new();
        public int SaveCount { get; private set; }

        public Task<List<License>> GetAllAsync(
            int? licenseNumber,
            string? nationalNo,
            CancellationToken cancellationToken = default)
        {
            var licenses = Licenses.AsEnumerable();
            if (licenseNumber.HasValue)
            {
                licenses = licenses.Where(license => license.Id == licenseNumber.Value);
            }

            if (nationalNo is not null)
            {
                licenses = licenses.Where(license => license.Driver.Person.NationalNO == nationalNo);
            }

            return Task.FromResult(licenses.ToList());
        }

        public Task<License?> GetByIdAsync(int licenseNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult(Licenses.SingleOrDefault(license => license.Id == licenseNumber)
                ?? (OriginalLicense.Id == licenseNumber ? OriginalLicense : null));

        public Task<Application?> GetApplicationAsync(
            int applicationNumber,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Applications.SingleOrDefault(application => application.Id == applicationNumber));

        public Task<ApplicationType?> GetApplicationTypeAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(id switch
            {
                2 => new ApplicationType { Id = 2, Title = "Renewal", Fees = 10m },
                3 => new ApplicationType { Id = 3, Title = "Lost replacement", Fees = 20m },
                4 => new ApplicationType { Id = 4, Title = "Damaged replacement", Fees = 20m },
                _ => null
            });

        public Task<LocalDrivingLicenseApplication?> GetLocalApplicationAsync(
            int applicationNumber,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(LocalApplication.ApplicationId == applicationNumber ? LocalApplication : null);

        public Task<Driver?> GetDriverByPersonIdAsync(
            int personId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(ExistingDriver?.PersonId == personId ? ExistingDriver : null);

        public Task<bool> HasLicenseForClassAsync(
            int personId,
            int licenseClassId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Licenses.Any(license =>
                license.Driver.PersonId == personId && license.LicenseClassId == licenseClassId));

        public Task<bool> HasUnfinishedApplicationAsync(
            int personId,
            int applicationTypeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Applications.Any(application =>
                application.ApplicantPersonId == personId
                && application.ApplicationTypeId == applicationTypeId
                && application.Status == ApplicationStatus.New));

        public Task<bool> HasActiveDetentionAsync(
            int licenseNumber,
            CancellationToken cancellationToken = default) => Task.FromResult(IsDetained);

        public Task<bool> HasPassedVisionTestAsync(
            int applicationNumber,
            CancellationToken cancellationToken = default) => Task.FromResult(PassedVisionTest);

        public Task<bool> HasPassedRequiredTestsInSequenceAsync(
            int localApplicationId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(PassedRequiredTestsInSequence);

        public void AddDriver(Driver driver)
        {
            driver.Id = 1;
            AddedDrivers.Add(driver);
        }

        public void AddLicense(License license)
        {
            license.Id = 55 + Licenses.Count;
            Licenses.Add(license);
        }

        public void AddApplication(Application application)
        {
            application.Id = 80 + Applications.Count;
            Applications.Add(application);
        }

        public void AddActivity(ActivityLog activity) => Activities.Add(activity);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(++SaveCount);

        public Task<int> SaveChangesAndRecordActivityAsync(
            License license,
            ActivityLog activity,
            CancellationToken cancellationToken = default)
        {
            activity.RecordId = license.Id;
            AddActivity(activity);
            return Task.FromResult(++SaveCount);
        }

        public Task<int> SaveApplicationAndRecordActivityAsync(
            Application application,
            ActivityLog activity,
            CancellationToken cancellationToken = default)
        {
            activity.RecordId = application.Id;
            AddActivity(activity);
            return Task.FromResult(++SaveCount);
        }

        public Application CreateRenewalApplication()
        {
            OriginalLicense.ExpirationDate = new DateTime(2029, 1, 2);
            var applicationType = new ApplicationType { Id = 2, Title = "Renewal", Fees = 10m };
            var application = new Application
            {
                Id = 80,
                ApplicantPersonId = OriginalLicense.Driver.PersonId,
                ApplicantPerson = OriginalLicense.Driver.Person,
                ApplicationTypeId = applicationType.Id,
                ApplicationType = applicationType,
                ApplicationDate = Now.UtcDateTime,
                LastStatusDate = Now.UtcDateTime,
                PaidFees = applicationType.Fees,
                Status = ApplicationStatus.New,
                RelatedLicenseId = OriginalLicense.Id,
                RelatedLicense = OriginalLicense,
                CreatedByUserId = 7
            };
            Applications.Add(application);
            return application;
        }

        private static License CreateOriginalLicense()
        {
            var localApplication = CreateLocalApplication();
            var driver = new Driver
            {
                Id = 9,
                PersonId = localApplication.Application.ApplicantPersonId,
                Person = localApplication.Application.ApplicantPerson,
                CreatedByUserId = 7,
                CreatedDate = Now.UtcDateTime
            };
            return new License
            {
                Id = 40,
                ApplicationId = 23,
                DriverId = driver.Id,
                Driver = driver,
                LicenseClassId = localApplication.LicenseClassId,
                LicenseClass = localApplication.LicenseClass,
                IssueDate = new DateTime(2020, 1, 2),
                ExpirationDate = new DateTime(2029, 1, 2),
                IsActive = true,
                CreatedByUserId = 7
            };
        }

        private static LocalDrivingLicenseApplication CreateLocalApplication()
        {
            var person = new Person
            {
                Id = 1,
                NationalNO = "N-1",
                FirstName = "Test",
                LastName = "Applicant",
                DateOfBirth = new DateTime(2000, 1, 1),
                ImagePath = "person.png"
            };
            var licenseClass = new LicenseClass
            {
                Id = 3,
                Name = "Class 3",
                MinimumAllowedAge = 18,
                DefaultValidityLength = 10,
                Fees = 20m
            };
            var applicationType = new ApplicationType
            {
                Id = 1,
                Title = "New local driving license",
                Fees = 5m
            };
            var application = new Application
            {
                Id = 23,
                ApplicantPersonId = person.Id,
                ApplicantPerson = person,
                ApplicationTypeId = applicationType.Id,
                ApplicationType = applicationType,
                CreatedByUserId = 7,
                ApplicationDate = Now.UtcDateTime,
                LastStatusDate = Now.UtcDateTime,
                Status = ApplicationStatus.New,
                PaidFees = 25m
            };

            return new LocalDrivingLicenseApplication
            {
                Id = 3,
                ApplicationId = application.Id,
                LicenseClassId = licenseClass.Id,
                Application = application,
                LicenseClass = licenseClass
            };
        }
    }
}
