using System.Text.Json;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;

namespace DVLD.Business.Tests;

public class UserServiceTests
{
    private readonly UserTestRepository _users = new();
    private readonly PersonTestRepository _people = new();
    private readonly ActivityLogTestRepository _activities = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _people.Add(new Person { FirstName = "Amine", NationalNO = "TEST-1", DateOfBirth = new DateTime(1995, 6, 15) });
        _people.Add(new Person { FirstName = "Sara", NationalNO = "TEST-2", DateOfBirth = new DateTime(1996, 7, 16) });
        _service = new UserService(_users, _people, _activities, TimeProvider.System);
    }

    private static UserRequest Request(int personId = 1, string userName = "amine") => new()
    {
        PersonId = personId,
        UserName = userName,
        Password = "Test-password-123"
    };

    [Fact]
    public async Task Create_HashesPassword_AndReturnsPersonWithoutCredentials()
    {
        var request = Request(userName: "  amine  ");
        var response = await _service.CreateAsync(request, actingUserId: 7);
        var stored = Assert.Single(_users.Users);

        Assert.Equal("amine", response.UserName);
        Assert.Equal("Employee", response.Role);
        Assert.Equal("Employee", stored.Role);
        Assert.Equal("Amine", response.Person.FirstName);
        Assert.NotEqual(request.Password, stored.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(request.Password, stored.PasswordHash));
        Assert.DoesNotContain("password", JsonSerializer.Serialize(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Create_RejectsMissingPerson_WithoutSaving()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.CreateAsync(Request(personId: 99), actingUserId: 7));
        Assert.Empty(_users.Users);
        Assert.Equal(0, _users.SaveCount);
    }

    [Fact]
    public async Task Create_RejectsDuplicateUserName_AfterTrimming()
    {
        await _service.CreateAsync(Request(), actingUserId: 7);
        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(Request(2, "  amine  "), actingUserId: 7));
        Assert.Single(_users.Users);
        Assert.Equal(1, _users.SaveCount);
    }

    [Fact]
    public async Task Create_RejectsSecondAccountForPerson()
    {
        await _service.CreateAsync(Request(), actingUserId: 7);
        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(Request(userName: "another"), actingUserId: 7));
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task Create_RejectsPasswordOverBcryptByteLimit()
    {
        var request = Request();
        request.Password = new string('é', 37);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, actingUserId: 7));
        Assert.Empty(_users.Users);
    }

    [Fact]
    public async Task Create_RejectsUserNameTooShortAfterTrimming()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.CreateAsync(Request(userName: " ab "), actingUserId: 7));
        Assert.Empty(_users.Users);
    }

    [Fact]
    public async Task Create_RejectsRoleOutsideExistingStaffRoles()
    {
        var request = Request();
        request.Role = "Supervisor";

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.CreateAsync(request, actingUserId: 7));

        Assert.Empty(_users.Users);
        Assert.Empty(_activities.Activities);
    }

    [Fact]
    public async Task Update_AllowsOwnUserNameAndPerson_AndChangesPasswordAndStatus()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        var request = Request();
        request.Role = "Admin";
        request.Password = "Changed-password-123";
        request.IsActive = false;

        await _service.UpdateAsync(response.Id, request, actingUserId: 7);
        var updated = await _service.GetByIdAsync(response.Id, actingUserId: 7);
        Assert.False(updated.IsActive);
        Assert.Equal("Admin", updated.Role);
        Assert.True(BCrypt.Net.BCrypt.Verify(request.Password, _users.Users[0].PasswordHash));
    }

    [Fact]
    public async Task FailedUpdate_DoesNotChangeTrackedUser()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        await _service.CreateAsync(Request(2, "sara"), actingUserId: 7);
        var hash = _users.Users[0].PasswordHash;

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.UpdateAsync(response.Id, Request(2, "changed"), actingUserId: 7));
        var unchanged = await _service.GetByIdAsync(response.Id, actingUserId: 7);
        Assert.Equal("amine", unchanged.UserName);
        Assert.Equal(1, unchanged.PersonId);
        Assert.Equal(hash, _users.Users[0].PasswordHash);
        Assert.Equal(2, _users.SaveCount);
    }

    [Fact]
    public async Task GetAllAndDelete_KeepPersonRecord()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        Assert.Equal(response.Id, Assert.Single(await _service.GetAllAsync(actingUserId: 7)).Id);

        await _service.DeleteAsync(response.Id, actingUserId: 7);
        Assert.Empty(await _service.GetAllAsync(actingUserId: 7));
        Assert.Equal(2, _people.People.Count);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(response.Id, actingUserId: 7));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(response.Id, Request(), actingUserId: 7));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(response.Id, actingUserId: 7));
    }
}
