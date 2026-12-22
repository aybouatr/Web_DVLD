using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DVLD.Data.IntegrationTests;

public class ApplicationRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public ApplicationRepositoryTests(PostgresFixture database) => _database = database;

    private async Task<Application> CreateApplication()
    {
        await using var context = _database.CreateContext();
        var user = new User
        {
            UserName = Guid.NewGuid().ToString("N"), PasswordHash = "test-hash",
            Person = new Person
            {
                NationalNO = Guid.NewGuid().ToString("N")[..20], FirstName = "Amine", LastName = "Bennani",
                DateOfBirth = new DateTime(1995, 6, 15), Address = "10 Example Street", Phone = "0612345678",
                FK_NationalityCountry = 1
            }
        };
        var type = new ApplicationType { Title = "Test application type", Fees = 25.1234m };
        context.Users.Add(user);
        context.ApplicationTypes.Add(type);
        await context.SaveChangesAsync();

        var application = new Application
        {
            ApplicantPersonId = user.PersonId, CreatedByUserId = user.Id,
            ApplicationTypeId = type.Id, ApplicationType = type, PaidFees = type.Fees,
            ApplicationDate = new DateTime(2026, 1, 1, 12, 0, 0),
            LastStatusDate = new DateTime(2026, 1, 1, 12, 0, 0)
        };
        var repository = new ApplicationRepository(context);
        repository.Add(application);
        await repository.SaveChangesAsync();
        return application;
    }

    [Fact]
    public async Task Crud_PersistsRelationshipsFeesStatusAndDates_AcrossContexts()
    {
        var application = await CreateApplication();
        await using (var context = _database.CreateContext())
        {
            var repository = new ApplicationRepository(context);
            var stored = await repository.GetByIdAsync(application.Id);
            Assert.NotNull(stored);
            Assert.Equal("Test application type", stored.ApplicationType.Title);
            Assert.Equal(25.1234m, stored.PaidFees);
            Assert.Equal(application.ApplicationDate, stored.ApplicationDate);
            Assert.Equal(DateTimeKind.Unspecified, stored.ApplicationDate.Kind);
            Assert.Equal(ApplicationStatus.New, stored.Status);
            Assert.Contains(await repository.GetAllAsync(null, null, null), item => item.Id == application.Id);
            Assert.Contains(await new ApplicationTypeRepository(context).GetAllAsync(),
                type => type.Id == application.ApplicationTypeId);
            Assert.True(await repository.PersonExistsAsync(application.ApplicantPersonId));
            Assert.True(await repository.UserExistsAsync(application.CreatedByUserId));

            stored.Status = ApplicationStatus.Completed;
            stored.LastStatusDate = stored.ApplicationDate.AddDays(1);
            await repository.SaveChangesAsync();
        }

        await using (var context = _database.CreateContext())
        {
            var repository = new ApplicationRepository(context);
            var stored = await repository.GetByIdAsync(application.Id);
            Assert.NotNull(stored);
            Assert.Equal(ApplicationStatus.Completed, stored.Status);
            Assert.Equal(application.ApplicationDate.AddDays(1), stored.LastStatusDate);
            repository.Remove(stored);
            await repository.SaveChangesAsync();
        }

        await using var verification = _database.CreateContext();
        Assert.Null(await verification.Applications.FindAsync(application.Id));
        Assert.NotNull(await verification.People.FindAsync(application.ApplicantPersonId));
        Assert.NotNull(await verification.Users.FindAsync(application.CreatedByUserId));
        Assert.NotNull(await verification.ApplicationTypes.FindAsync(application.ApplicationTypeId));
    }

    [Fact]
    public async Task Database_BlocksDeletingCreatorOrType_ReferencedByApplication()
    {
        var application = await CreateApplication();
        await using (var context = _database.CreateContext())
        {
            context.Users.Remove((await context.Users.FindAsync(application.CreatedByUserId))!);
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Equal("applications_createdbyuserid_foreign",
                Assert.IsType<PostgresException>(exception.InnerException).ConstraintName);
        }

        await using var typeContext = _database.CreateContext();
        typeContext.ApplicationTypes.Remove((await typeContext.ApplicationTypes.FindAsync(application.ApplicationTypeId))!);
        var typeException = await Assert.ThrowsAsync<DbUpdateException>(() => typeContext.SaveChangesAsync());
        Assert.Equal("applications_applicationtypeid_foreign",
            Assert.IsType<PostgresException>(typeException.InnerException).ConstraintName);
    }
}
