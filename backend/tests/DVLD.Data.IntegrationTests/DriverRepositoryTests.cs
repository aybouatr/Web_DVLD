using DVLD.Data.Repositories;

namespace DVLD.Data.IntegrationTests;

public class DriverRepositoryTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task DriverQueries_WorkAgainstInitializedSchema()
    {
        await using var context = database.CreateContext();
        var repository = new DriverRepository(context);

        Assert.Empty(await repository.GetAllAsync(null));
        Assert.Empty(await repository.GetAllAsync("missing-national-number"));
        Assert.Null(await repository.GetByIdAsync(int.MaxValue));
    }
}
