using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

public class ApplicationServiceTests
{
    private readonly ApplicationTestRepository _repository = new();
    private readonly ApplicationService _service;

    public ApplicationServiceTests() => _service = new ApplicationService(_repository);

    private static ApplicationRequest Request() => new()
    {
        ApplicantPersonId = 1,
        ApplicationTypeId = 1,
        CreatedByUserId = 3
    };

    [Fact]
    public async Task Create_StartsNew_UsesTypeFee_AndSetsServerDates()
    {
        var response = await _service.CreateAsync(Request());
        var stored = Assert.Single(_repository.Applications);

        Assert.Equal(ApplicationStatus.New, response.Status);
        Assert.Equal(20.1234m, response.PaidFees);
        Assert.Equal("New local driving license", response.ApplicationTypeTitle);
        Assert.Equal(response.ApplicationDate, response.LastStatusDate);
        Assert.Equal(DateTimeKind.Utc, response.ApplicationDate.Kind);
        Assert.Equal(DateTimeKind.Unspecified, stored.ApplicationDate.Kind);
        Assert.InRange(response.ApplicationDate, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Theory]
    [InlineData(99, 1, 3)]
    [InlineData(1, 99, 3)]
    [InlineData(1, 1, 99)]
    public async Task Create_RejectsMissingReferences_WithoutSaving(int personId, int typeId, int userId)
    {
        var request = Request();
        request.ApplicantPersonId = personId;
        request.ApplicationTypeId = typeId;
        request.CreatedByUserId = userId;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
        Assert.Empty(_repository.Applications);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Theory]
    [InlineData(ApplicationStatus.Canceled)]
    [InlineData(ApplicationStatus.Completed)]
    public async Task Create_RejectsAnApplicationThatDoesNotStartNew(ApplicationStatus status)
    {
        var request = Request();
        request.Status = status;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
        Assert.Empty(_repository.Applications);
    }

    [Fact]
    public async Task Update_KeepsOriginalFeeAndDates_WhenTypeAndStatusStayTheSame()
    {
        var created = await _service.CreateAsync(Request());
        _repository.Types[0].Fees = 50m;
        var request = Request();
        request.ApplicantPersonId = 2;

        await _service.UpdateAsync(created.Id, request);

        var response = await _service.GetByIdAsync(created.Id);
        Assert.Equal(2, response.ApplicantPersonId);
        Assert.Equal(created.PaidFees, response.PaidFees);
        Assert.Equal(created.ApplicationDate, response.ApplicationDate);
        Assert.Equal(created.LastStatusDate, response.LastStatusDate);
    }

    [Fact]
    public async Task Update_ChangesStatusDate_AndUsesFeeOfNewType()
    {
        var created = await _service.CreateAsync(Request());
        var stored = _repository.Applications[0];
        stored.LastStatusDate = stored.LastStatusDate.AddDays(-1);
        var previousStatusDate = stored.LastStatusDate;
        var request = Request();
        request.Status = ApplicationStatus.Completed;
        request.ApplicationTypeId = 2;

        await _service.UpdateAsync(created.Id, request);

        var response = await _service.GetByIdAsync(created.Id);
        Assert.Equal(ApplicationStatus.Completed, response.Status);
        Assert.Equal(7.5m, response.PaidFees);
        Assert.Equal("Renew driving license", response.ApplicationTypeTitle);
        Assert.Equal(created.ApplicationDate, response.ApplicationDate);
        Assert.True(stored.LastStatusDate > previousStatusDate);
    }

    [Theory]
    [InlineData(99, ApplicationStatus.Completed)]
    [InlineData(3, (ApplicationStatus)99)]
    public async Task InvalidUpdate_DoesNotChangeTrackedApplication(int userId, ApplicationStatus status)
    {
        var created = await _service.CreateAsync(Request());
        var request = Request();
        request.ApplicantPersonId = 2;
        request.ApplicationTypeId = 2;
        request.CreatedByUserId = userId;
        request.Status = status;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(created.Id, request));

        var response = await _service.GetByIdAsync(created.Id);
        Assert.Equal(created.ApplicantPersonId, response.ApplicantPersonId);
        Assert.Equal(created.ApplicationTypeId, response.ApplicationTypeId);
        Assert.Equal(created.Status, response.Status);
        Assert.Equal(created.LastStatusDate, response.LastStatusDate);
        Assert.Equal(created.PaidFees, response.PaidFees);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task MissingApplication_AndMissingType_ReturnNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(99));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(99, Request()));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(99));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetTypeByIdAsync(99));
    }

    private sealed class ApplicationTestRepository : IApplicationRepository
    {
        public List<Application> Applications { get; } = new();
        public List<ApplicationType> Types { get; } = new()
        {
            new() { Id = 1, Title = "New local driving license", Fees = 20.1234m },
            new() { Id = 2, Title = "Renew driving license", Fees = 7.5m }
        };
        public int SaveCount { get; private set; }

        public Task<List<Application>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Applications.OrderBy(application => application.Id).ToList());

        public Task<Application?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Applications.SingleOrDefault(application => application.Id == id));

        public Task<List<ApplicationType>> GetTypesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Types);

        public Task<ApplicationType?> GetTypeByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Types.SingleOrDefault(type => type.Id == id));

        public Task<bool> PersonExistsAsync(int personId, CancellationToken cancellationToken = default) =>
            Task.FromResult(personId is 1 or 2);

        public Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(userId == 3);

        public void Add(Application application)
        {
            application.Id = Applications.Count + 1;
            Applications.Add(application);
        }

        public void Remove(Application application) => Applications.Remove(application);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(++SaveCount);
    }
}
