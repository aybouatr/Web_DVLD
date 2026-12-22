using DVLD.Data.Entities;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.IntegrationTests;

public class ApplicationTypeRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;
    public ApplicationTypeRepositoryTests(PostgresFixture database) => _database = database;

    [Fact]
    public async Task Catalog_HasSevenTypes_AndSeedPreservesConfiguredValues()
    {
        await using var context = _database.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var repository = new ApplicationTypeRepository(context);
        var types = await repository.GetAllAsync();
        Assert.Equal(Enumerable.Range(1, 7), types.Select(type => type.Id));
        Assert.Equal(new decimal[] { 5, 10, 20, 20, 5, 20, 5 }, types.Select(type => type.Fees));
        Assert.Empty(context.ChangeTracker.Entries<ApplicationType>());

        var type = (await repository.GetByIdAsync(1))!;
        type.Title = "Configured title";
        type.Fees = 19.1234m;
        await repository.SaveChangesAsync();
        await context.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "database", "05-application-types.sql")));
        context.ChangeTracker.Clear();
        var preserved = (await repository.GetByIdAsync(1))!;
        Assert.Equal("Configured title", preserved.Title);
        Assert.Equal(19.1234m, preserved.Fees);
        Assert.Equal(7, (await repository.GetAllAsync()).Count);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task TypeEdit_AndAuditEntry_PersistTogetherAcrossContexts()
    {
        var newFee = 10.4321m;
        await using (var context = _database.CreateContext())
        {
            var repository = new ApplicationTypeRepository(context);
            var type = (await repository.GetByIdAsync(2))!;
            type.Fees = newFee;
            repository.AddActivity(new ActivityLog
            {
                Action = "ApplicationTypes.Update", RecordId = 2, UserId = 42,
                OccurredAt = new DateTime(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            });
            Assert.Equal(2, await repository.SaveChangesAsync());
        }
        await using var verification = _database.CreateContext();
        Assert.Equal(newFee, (await verification.ApplicationTypes.FindAsync(2))!.Fees);
        var activity = Assert.Single(await verification.ActivityLogs.Where(log => log.UserId == 42).ToListAsync());
        Assert.Equal(2, activity.RecordId);
        Assert.Equal("ApplicationTypes.Update", activity.Action);
        Assert.Equal(DateTimeKind.Utc, activity.OccurredAt.Kind);
        // Restore the shared fixture's catalog for other tests.
        (await verification.ApplicationTypes.FindAsync(2))!.Fees = 10m;
        await verification.SaveChangesAsync();
    }

    [Fact]
    public async Task FailedAuditInsert_RollsBackTypeEdit()
    {
        await using (var context = _database.CreateContext())
        {
            var repository = new ApplicationTypeRepository(context);
            var type = (await repository.GetByIdAsync(1))!;
            type.Fees = 99m;
            repository.AddActivity(new ActivityLog
            {
                Action = new string('a', 101), UserId = 55, RecordId = 1, OccurredAt = DateTime.UtcNow
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());
        }
        await using var verification = _database.CreateContext();
        Assert.Equal(5m, (await verification.ApplicationTypes.FindAsync(1))!.Fees);
        Assert.False(await verification.ActivityLogs.AnyAsync(log => log.UserId == 55));
    }
}
