using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Data.IntegrationTests;

public class SpecialLicenseRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public SpecialLicenseRepositoryTests(PostgresFixture database) => _database = database;

    [Fact]
    public async Task DetentionAndInternationalLicenseRecords_RoundTripWithRelationships()
    {
        await using var context = _database.CreateContext();
        var unique = Guid.NewGuid().ToString("N");
        var country = new Country { Name = $"Country-{unique[..8]}", Flag = "x" };
        context.Countries.Add(country);
        await context.SaveChangesAsync();

        var person = new Person
        {
            NationalNO = $"S{unique[..10]}",
            FirstName = "Special",
            LastName = "License",
            DateOfBirth = new DateTime(1990, 1, 1),
            Address = "Test address",
            Gender = true,
            Phone = "0000000000",
            FK_NationalityCountry = country.Id,
            NationalityCountry = country
        };
        var user = new User
        {
            Person = person,
            UserName = $"S{unique[..10]}",
            PasswordHash = "test-hash"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var driver = new Driver
        {
            PersonId = person.Id,
            Person = person,
            CreatedByUserId = user.Id,
            CreatedDate = new DateTime(2030, 1, 1)
        };
        context.Drivers.Add(driver);
        await context.SaveChangesAsync();

        var applicationType = (await context.ApplicationTypes.FindAsync(1))!;
        var licenseClass = (await context.LicenseClasses.FindAsync(3))!;
        var application = new Application
        {
            ApplicantPerson = person,
            ApplicantPersonId = person.Id,
            ApplicationType = applicationType,
            ApplicationTypeId = applicationType.Id,
            ApplicationDate = new DateTime(2030, 1, 1),
            LastStatusDate = new DateTime(2030, 1, 1),
            PaidFees = 25m,
            Status = ApplicationStatus.Completed,
            CreatedByUserId = user.Id
        };
        context.Applications.Add(application);
        await context.SaveChangesAsync();

        var domesticLicense = new License
        {
            ApplicationId = application.Id,
            DriverId = driver.Id,
            Driver = driver,
            LicenseClassId = licenseClass.Id,
            LicenseClass = licenseClass,
            IssueDate = new DateTime(2030, 1, 1),
            ExpirationDate = new DateTime(2040, 1, 1),
            PaidFees = licenseClass.Fees,
            IsActive = true,
            IssueReason = LicenseIssueReason.New,
            CreatedByUserId = user.Id
        };
        context.Licenses.Add(domesticLicense);
        await context.SaveChangesAsync();

        var detentionRepository = new DetentionRepository(context);
        var detention = new DetainedLicense
        {
            LicenseId = domesticLicense.Id,
            License = domesticLicense,
            DetainDate = new DateTime(2030, 2, 1),
            FineFees = 100m,
            Reason = "Test detention",
            CreatedByUserId = user.Id,
            IsReleased = false
        };
        detentionRepository.AddDetention(detention);
        await detentionRepository.SaveChangesAndRecordActivityAsync(
            new ActivityLog
            {
                UserId = user.Id,
                Action = "Detentions.Create",
                OccurredAt = new DateTime(2030, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            () => detention.Id);

        var detentionResponse = Assert.Single(await detentionRepository.GetAllAsync(domesticLicense.Id, false));
        Assert.Equal("Test detention", detentionResponse.Reason);
        Assert.Equal(person.NationalNO, detentionResponse.License.Driver.Person.NationalNO);
        Assert.True(await detentionRepository.HasActiveDetentionAsync(domesticLicense.Id));

        var internationalType = (await context.ApplicationTypes.FindAsync(6))!;
        var internationalApplication = new Application
        {
            ApplicantPerson = person,
            ApplicantPersonId = person.Id,
            ApplicationType = internationalType,
            ApplicationTypeId = internationalType.Id,
            ApplicationDate = new DateTime(2030, 3, 1),
            LastStatusDate = new DateTime(2030, 3, 1),
            PaidFees = internationalType.Fees,
            Status = ApplicationStatus.Completed,
            CreatedByUserId = user.Id
        };
        var internationalLicense = new InternationalLicense
        {
            Application = internationalApplication,
            Driver = driver,
            License = domesticLicense,
            IssueDate = new DateTime(2030, 3, 1),
            ExpirationDate = new DateTime(2031, 3, 1),
            IsActive = true,
            CreatedByUserId = user.Id
        };
        var internationalRepository = new InternationalLicenseRepository(context);
        internationalRepository.AddApplication(internationalApplication);
        internationalRepository.AddInternationalLicense(internationalLicense);
        await internationalRepository.SaveChangesAndRecordActivityAsync(
            new ActivityLog
            {
                UserId = user.Id,
                Action = "InternationalLicenses.Issue",
                OccurredAt = new DateTime(2030, 3, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            () => internationalLicense.Id);

        var savedInternationalLicense = Assert.Single(
            await internationalRepository.GetAllAsync(internationalLicense.Id, person.NationalNO));
        Assert.Equal(person.NationalNO, savedInternationalLicense.Driver.Person.NationalNO);
        Assert.Equal(domesticLicense.Id, savedInternationalLicense.LicenseId);
        Assert.True(await internationalRepository.HasActiveInternationalLicenseAsync(driver.Id));
        Assert.True(await internationalRepository.HasActiveDetentionAsync(domesticLicense.Id));

        var replacementApplicationType = (await context.ApplicationTypes.FindAsync(3))!;
        var replacementApplication = new Application
        {
            ApplicantPerson = person,
            ApplicantPersonId = person.Id,
            ApplicationType = replacementApplicationType,
            ApplicationTypeId = replacementApplicationType.Id,
            ApplicationDate = new DateTime(2030, 4, 1),
            LastStatusDate = new DateTime(2030, 4, 1),
            PaidFees = replacementApplicationType.Fees,
            Status = ApplicationStatus.Completed,
            CreatedByUserId = user.Id,
            RelatedLicenseId = domesticLicense.Id,
            RelatedLicense = domesticLicense
        };
        var replacement = new License
        {
            Application = replacementApplication,
            Driver = driver,
            LicenseClass = licenseClass,
            IssueDate = new DateTime(2030, 4, 1),
            ExpirationDate = domesticLicense.ExpirationDate,
            PaidFees = 0m,
            IsActive = true,
            IssueReason = LicenseIssueReason.ReplacementForLost,
            CreatedByUserId = user.Id
        };
        domesticLicense.IsActive = false;
        var licenseRepository = new LicenseRepository(context);
        licenseRepository.AddApplication(replacementApplication);
        licenseRepository.AddLicense(replacement);
        await licenseRepository.SaveChangesAndRecordActivityAsync(
            replacement,
            new ActivityLog
            {
                UserId = user.Id,
                Action = "Licenses.ReplaceLost",
                OccurredAt = new DateTime(2030, 4, 1, 0, 0, 0, DateTimeKind.Utc)
            });

        Assert.Equal(replacementApplication.Id, replacement.ApplicationId);
        Assert.Equal(domesticLicense.Id,
            (await licenseRepository.GetApplicationAsync(replacementApplication.Id))!.RelatedLicenseId);
        Assert.Contains(await licenseRepository.GetAllAsync(replacement.Id, person.NationalNO),
            license => license.IssueReason == LicenseIssueReason.ReplacementForLost);
    }
}
