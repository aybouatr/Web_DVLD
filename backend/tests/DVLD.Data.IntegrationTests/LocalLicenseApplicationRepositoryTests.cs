using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.IntegrationTests;

public class LocalLicenseApplicationRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public LocalLicenseApplicationRepositoryTests(PostgresFixture database) => _database = database;

    [Fact]
    public async Task LocalApplicationQueries_WorkAgainstInitializedSchema()
    {
        await using var context = _database.CreateContext();
        var repository = new LocalLicenseApplicationRepository(context);

        var classes = await context.LicenseClasses.OrderBy(licenseClass => licenseClass.Id).ToListAsync();
        Assert.Equal(7, classes.Count);
        Assert.Equal("Regular cars/light vehicles", classes[2].Name);
        Assert.Equal(20m, classes[2].Fees);

        Assert.Empty(await repository.GetAllAsync(null, null, null));
        Assert.Null(await repository.GetByApplicationNumberAsync(1));
        Assert.Null(await repository.GetPersonByIdAsync(1));
        Assert.Null(await repository.GetLicenseClassByIdAsync(99));
        Assert.NotNull(await repository.GetApplicationTypeByIdAsync(1));
        Assert.False(await repository.HasLicenseForClassAsync(1, 1));
        Assert.False(await repository.HasUnfinishedApplicationAsync(1, 1, null));
    }
}
