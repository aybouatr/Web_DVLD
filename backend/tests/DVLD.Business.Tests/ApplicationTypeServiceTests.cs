using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class ApplicationTypeServiceTests
{
    private readonly TypeTestRepository _repository = new();
    private readonly ApplicationTypeService _service;
    private static readonly DateTimeOffset Now = new(2030, 1, 2, 12, 30, 0, TimeSpan.Zero);

    public ApplicationTypeServiceTests() => _service = new ApplicationTypeService(_repository, new TestClock());

    [Fact]
    public async Task Reads_ReturnTypeDetails_AndRecordTheActingUser()
    {
        var types = await _service.GetAllAsync(7);
        Assert.Equal(new[] { 1, 2 }, types.Select(type => type.Id));
        Assert.Equal("New local driving license", types[0].Title);
        Assert.Equal(5m, types[0].Fees);
        var found = await _service.GetByIdAsync(2, 9);
        Assert.Equal("Renew driving license", found.Title);

        Assert.Equal(2, _repository.SaveCount);
        Assert.Collection(_repository.Activities,
            activity =>
            {
                Assert.Equal("ApplicationTypes.List", activity.Action);
                Assert.Equal(7, activity.UserId);
                Assert.Null(activity.RecordId);
            },
            activity =>
            {
                Assert.Equal("ApplicationTypes.View", activity.Action);
                Assert.Equal(9, activity.UserId);
                Assert.Equal(2, activity.RecordId);
            });
        Assert.All(_repository.Activities, activity => Assert.Equal(Now.UtcDateTime, activity.OccurredAt));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("7.1234")]
    [InlineData("99999999.9999")]
    public async Task Update_NormalizesTitle_AndSavesWithAnAuditEntry(string rawFees)
    {
        var fees = decimal.Parse(rawFees, System.Globalization.CultureInfo.InvariantCulture);
        await _service.UpdateAsync(1, new ApplicationTypeRequest { Title = "  Updated title  ", Fees = fees }, 12);

        Assert.Equal("Updated title", _repository.Types[0].Title);
        Assert.Equal(fees, _repository.Types[0].Fees);
        Assert.Equal(1, _repository.SaveCount);
        var activity = Assert.Single(_repository.Activities);
        Assert.Equal("ApplicationTypes.Update", activity.Action);
        Assert.Equal(1, activity.RecordId);
        Assert.Equal(12, activity.UserId);
        Assert.Equal(Now.UtcDateTime, activity.OccurredAt);
    }

    public static IEnumerable<object?[]> InvalidRequests()
    {
        yield return new object?[] { null, 5m };
        yield return new object?[] { " ", 5m };
        yield return new object?[] { new string('a', 151), 5m };
        yield return new object?[] { "Changed", null };
        yield return new object?[] { "Changed", -0.0001m };
        yield return new object?[] { "Changed", 100000000m };
        yield return new object?[] { "Changed", 1.00001m };
    }

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task InvalidUpdate_DoesNotChangeTypeOrRecordSuccess(string? title, decimal? fees)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(1,
            new ApplicationTypeRequest { Title = title!, Fees = fees }, 12));

        Assert.Equal("New local driving license", _repository.Types[0].Title);
        Assert.Equal(5m, _repository.Types[0].Fees);
        Assert.Empty(_repository.Activities);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task MissingType_ReturnsNotFoundWithoutSaving()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(99, 12));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(99,
            new ApplicationTypeRequest { Title = "New title", Fees = 10m }, 12));
        Assert.Empty(_repository.Activities);
        Assert.Equal(0, _repository.SaveCount);
    }

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TypeTestRepository : IApplicationTypeRepository
    {
        public List<ApplicationType> Types { get; } = new()
        {
            new() { Id = 1, Title = "New local driving license", Fees = 5m },
            new() { Id = 2, Title = "Renew driving license", Fees = 10m }
        };
        public List<ActivityLog> Activities { get; } = new();
        public int SaveCount { get; private set; }

        public Task<List<ApplicationType>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(Types);
        public Task<ApplicationType?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Types.SingleOrDefault(type => type.Id == id));
        public void AddActivity(ActivityLog activity) => Activities.Add(activity);
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(++SaveCount);
    }
}
