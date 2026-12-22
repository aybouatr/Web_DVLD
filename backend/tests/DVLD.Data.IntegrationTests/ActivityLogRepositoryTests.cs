using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Data.IntegrationTests;

public class ActivityLogRepositoryTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task GetAll_FiltersByActorActionRecordAndUtcRange()
    {
        await using var context = database.CreateContext();
        var repository = new ActivityLogRepository(context);
        var userId = Random.Shared.Next(1_000_000, int.MaxValue);
        var recordId = Random.Shared.Next(1, int.MaxValue);
        var occurredAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        var matching = new ActivityLog
        {
            UserId = userId,
            Action = $"TestAction.{Guid.NewGuid():N}",
            RecordId = recordId,
            OccurredAt = occurredAt.UtcDateTime
        };
        repository.AddActivity(matching);
        repository.AddActivity(new ActivityLog
        {
            UserId = userId,
            Action = $"OtherAction.{Guid.NewGuid():N}",
            RecordId = recordId + 1,
            OccurredAt = occurredAt.UtcDateTime
        });
        await repository.SaveChangesAsync();

        var entries = await repository.GetAllAsync(
            userId,
            matching.Action,
            recordId,
            occurredAt.AddSeconds(-1),
            occurredAt.AddSeconds(1));

        var entry = Assert.Single(entries);
        Assert.Equal(matching.Id, entry.Id);
        Assert.Equal(userId, entry.UserId);
        Assert.Equal(recordId, entry.RecordId);
    }
}
