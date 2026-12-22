using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class DriverServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 2, 12, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetAll_FiltersByNationalNumberAndReturnsLicenseHistory()
    {
        var repository = new DriverRepositoryStub();
        var service = new DriverService(repository, new TestClock());

        var result = await service.GetAllAsync("  N-1  ", actingUserId: 7);

        var driver = Assert.Single(result);
        Assert.Equal(1, driver.DriverId);
        Assert.Equal("N-1", driver.NationalNo);
        Assert.Equal("Test Applicant", driver.FullName);
        Assert.Equal(new DateOnly(2000, 1, 1), driver.DateOfBirth);
        Assert.Equal(new DateTimeOffset(2020, 1, 2, 12, 30, 0, TimeSpan.Zero), driver.CreatedDate);
        var license = Assert.Single(driver.Licenses);
        Assert.Equal(55, license.LicenseNumber);
        Assert.Equal("Class 3", license.LicenseClassName);
        Assert.Equal("N-1", license.ApplicantNationalNo);
        Assert.Equal("N-1", repository.QueriedNationalNo);

        var activity = Assert.Single(repository.Activities);
        Assert.Equal("Drivers.List", activity.Action);
        Assert.Null(activity.RecordId);
        Assert.Equal(7, activity.UserId);
        Assert.Equal(Now.UtcDateTime, activity.OccurredAt);
    }

    [Fact]
    public async Task GetById_ThrowsNotFoundForUnknownDriver()
    {
        var repository = new DriverRepositoryStub { Driver = null };
        var service = new DriverService(repository, new TestClock());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetByIdAsync(404, actingUserId: 7));

        Assert.Empty(repository.Activities);
    }

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class DriverRepositoryStub : IDriverRepository
    {
        public Driver? Driver { get; set; } = CreateDriver();
        public string? QueriedNationalNo { get; private set; }
        public List<ActivityLog> Activities { get; } = new();

        public Task<List<Driver>> GetAllAsync(
            string? nationalNo,
            CancellationToken cancellationToken = default)
        {
            QueriedNationalNo = nationalNo;
            return Task.FromResult(Driver is not null
                && (nationalNo is null || Driver.Person.NationalNO == nationalNo)
                    ? new List<Driver> { Driver }
                    : new List<Driver>());
        }

        public Task<Driver?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Driver?.Id == id ? Driver : null);

        public void AddActivity(ActivityLog activity) => Activities.Add(activity);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(1);

        private static Driver CreateDriver()
        {
            var person = new Person
            {
                Id = 3,
                NationalNO = "N-1",
                FirstName = "Test",
                LastName = "Applicant",
                DateOfBirth = new DateTime(2000, 1, 1)
            };
            var driver = new Driver
            {
                Id = 1,
                PersonId = person.Id,
                Person = person,
                CreatedByUserId = 7,
                CreatedDate = new DateTime(2020, 1, 2, 12, 30, 0)
            };
            driver.Licenses.Add(new License
            {
                Id = 55,
                DriverId = driver.Id,
                Driver = driver,
                LicenseClassId = 3,
                LicenseClass = new LicenseClass { Id = 3, Name = "Class 3" },
                ApplicationId = 22,
                IssueDate = new DateTime(2020, 1, 2),
                ExpirationDate = new DateTime(2030, 1, 2),
                IsActive = true
            });
            return driver;
        }
    }
}
