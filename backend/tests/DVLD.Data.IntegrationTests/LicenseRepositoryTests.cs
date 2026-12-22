using DVLD.Data.Repositories;
using DVLD.Data.Entities;
using DVLD.Data.Enums;

namespace DVLD.Data.IntegrationTests;

public class LicenseRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public LicenseRepositoryTests(PostgresFixture database) => _database = database;

    [Fact]
    public async Task LicenseAndTestQueries_WorkAgainstInitializedSchema()
    {
        await using var context = _database.CreateContext();
        var repository = new LicenseRepository(context);

        Assert.NotNull(await repository.GetAllAsync(null, null));
        Assert.Null(await repository.GetByIdAsync(int.MaxValue));
        Assert.Null(await repository.GetApplicationAsync(int.MaxValue));
        Assert.Null(await repository.GetApplicationTypeAsync(int.MaxValue));
        Assert.Null(await repository.GetLocalApplicationAsync(int.MaxValue));
        Assert.Null(await repository.GetDriverByPersonIdAsync(int.MaxValue));
        Assert.False(await repository.HasLicenseForClassAsync(int.MaxValue, int.MaxValue));
        Assert.False(await repository.HasUnfinishedApplicationAsync(int.MaxValue, int.MaxValue));
        Assert.False(await repository.HasActiveDetentionAsync(int.MaxValue));
        Assert.False(await repository.HasPassedVisionTestAsync(int.MaxValue));
        Assert.False(await repository.HasPassedRequiredTestsInSequenceAsync(int.MaxValue));
    }

    [Fact]
    public async Task RequiredTestResults_MustBePassingAndInSequence()
    {
        await using var context = _database.CreateContext();
        var repository = new LicenseRepository(context);
        var unique = Guid.NewGuid().ToString("N");
        var country = new Country { Name = $"Country-{unique[..8]}", Flag = "x" };
        context.Countries.Add(country);
        await context.SaveChangesAsync();

        var person = new Person
        {
            NationalNO = $"L{unique[..10]}",
            FirstName = "License",
            LastName = "Applicant",
            DateOfBirth = new DateTime(2000, 1, 1),
            Address = "Test address",
            Gender = true,
            Phone = "0000000000",
            FK_NationalityCountry = country.Id,
            NationalityCountry = country
        };
        var user = new User
        {
            Person = person,
            PersonId = person.Id,
            UserName = $"L{unique[..10]}",
            PasswordHash = "test-hash"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var applicationType = (await context.ApplicationTypes.FindAsync(1))!;
        var licenseClass = (await context.LicenseClasses.FindAsync(3))!;
        var application = new Application
        {
            ApplicantPerson = person,
            ApplicantPersonId = person.Id,
            ApplicationType = applicationType,
            ApplicationTypeId = applicationType.Id,
            CreatedByUserId = user.Id,
            ApplicationDate = new DateTime(2030, 1, 1),
            LastStatusDate = new DateTime(2030, 1, 1),
            PaidFees = 25m,
            Status = ApplicationStatus.New
        };
        var localApplication = new LocalDrivingLicenseApplication
        {
            Application = application,
            LicenseClass = licenseClass,
            LicenseClassId = licenseClass.Id
        };
        context.LocalDrivingLicenseApplications.Add(localApplication);
        await context.SaveChangesAsync();

        var appointments = Enumerable.Range(1, 3)
            .Select(testTypeId => new TestAppointment
            {
                TestTypeId = testTypeId,
                ApplicationId = application.Id,
                LocalDrivingLicenseApplicationId = localApplication.Id,
                Application = application,
                AppointmentDate = new DateTime(2030, 1, testTypeId),
                PaidFees = 0m,
                CreatedByUserId = user.Id,
                IsLocked = true
            })
            .ToArray();
        context.TestAppointments.AddRange(appointments);
        await context.SaveChangesAsync();
        context.Tests.AddRange(appointments.Select(appointment => new Test
        {
            TestAppointmentId = appointment.Id,
            Result = true,
            CreatedByUserId = user.Id
        }));
        await context.SaveChangesAsync();

        Assert.True(await repository.HasPassedRequiredTestsInSequenceAsync(localApplication.Id));
        Assert.True(await repository.HasPassedVisionTestAsync(application.Id));

        appointments[0].AppointmentDate = new DateTime(2030, 1, 4);
        await context.SaveChangesAsync();
        Assert.False(await repository.HasPassedRequiredTestsInSequenceAsync(localApplication.Id));

        var laterFailedVision = new TestAppointment
        {
            TestTypeId = 1,
            ApplicationId = application.Id,
            LocalDrivingLicenseApplicationId = localApplication.Id,
            Application = application,
            AppointmentDate = new DateTime(2030, 1, 6),
            PaidFees = 10m,
            CreatedByUserId = user.Id,
            IsLocked = true
        };
        context.TestAppointments.Add(laterFailedVision);
        await context.SaveChangesAsync();
        context.Tests.Add(new Test
        {
            TestAppointmentId = laterFailedVision.Id,
            Result = false,
            CreatedByUserId = user.Id
        });
        await context.SaveChangesAsync();
        Assert.False(await repository.HasPassedVisionTestAsync(application.Id));

        var failedPracticalAppointment = new TestAppointment
        {
            TestTypeId = 3,
            ApplicationId = application.Id,
            LocalDrivingLicenseApplicationId = localApplication.Id,
            Application = application,
            AppointmentDate = new DateTime(2030, 1, 5),
            PaidFees = 0m,
            CreatedByUserId = user.Id,
            IsLocked = true
        };
        context.TestAppointments.Add(failedPracticalAppointment);
        await context.SaveChangesAsync();
        context.Tests.Add(new Test
        {
            TestAppointmentId = failedPracticalAppointment.Id,
            Result = false,
            CreatedByUserId = user.Id
        });
        await context.SaveChangesAsync();
        Assert.False(await repository.HasPassedRequiredTestsInSequenceAsync(localApplication.Id));
    }
}
