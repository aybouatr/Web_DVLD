using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class ActivityHistoryServiceTests
{
    [Fact]
    public async Task GetAll_ReturnsUtcEntriesAndRecordsAdministratorQuery()
    {
        var query = new ActivityQueryTestRepository();
        var logs = new ActivityLogTestRepository();
        var service = new ActivityHistoryService(query, logs, TimeProvider.System);
        var occurredAt = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Unspecified);
        query.Entries.Add(new ActivityLog
        {
            Id = 12,
            UserId = 7,
            Action = "People.Update",
            RecordId = 4,
            OccurredAt = occurredAt
        });

        var entries = await service.GetAllAsync(
            userId: 7,
            action: " People.Update ",
            recordId: 4,
            from: new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
            to: new DateTimeOffset(2030, 1, 3, 0, 0, 0, TimeSpan.Zero),
            actingUserId: 2);

        var entry = Assert.Single(entries);
        Assert.Equal(12, entry.Id);
        Assert.Equal(TimeSpan.Zero, entry.OccurredAt.Offset);
        Assert.Equal(DateTimeKind.Utc, entry.OccurredAt.UtcDateTime.Kind);
        Assert.Equal("People.Update", query.Action);
        Assert.Equal("ActivityHistory.List", Assert.Single(logs.Activities).Action);
        Assert.Equal(2, logs.Activities[0].UserId);
    }

    [Fact]
    public async Task GetAll_RejectsInvalidFiltersWithoutQueryingOrLogging()
    {
        var query = new ActivityQueryTestRepository();
        var logs = new ActivityLogTestRepository();
        var service = new ActivityHistoryService(query, logs, TimeProvider.System);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.GetAllAsync(
            userId: 0,
            action: null,
            recordId: null,
            from: null,
            to: null,
            actingUserId: 2));
        Assert.False(query.WasCalled);
        Assert.Empty(logs.Activities);
    }

    private sealed class ActivityQueryTestRepository : IActivityLogQueryRepository
    {
        public List<ActivityLog> Entries { get; } = new();
        public bool WasCalled { get; private set; }
        public string? Action { get; private set; }

        public Task<List<ActivityLog>> GetAllAsync(
            int? userId,
            string? action,
            int? recordId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            Action = action;
            return Task.FromResult(Entries);
        }
    }
}
