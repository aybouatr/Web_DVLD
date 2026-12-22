using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;

namespace DVLD.Business.Tests;

public class PersonServiceTests
{
    private readonly PersonTestRepository _people = new();
    private readonly ActivityLogTestRepository _activities = new();
    private readonly PersonService _service;

    public PersonServiceTests() => _service = new PersonService(_people, _activities, TimeProvider.System);

    private static PersonRequest Request() => new()
    {
        NationalNo = "  TEST-1  ",
        FirstName = "  Amine  ",
        SecondName = "  Mohamed  ",
        ThirdName = "  Ali  ",
        LastName = "Bennani",
        DateOfBirth = new DateOnly(1995, 6, 15),
        Gender = false,
        Address = "10 Example Street",
        Phone = "0612345678",
        NationalityCountryId = 1,
        ImagePath = "  "
    };

    [Fact]
    public async Task Create_PreservesFemaleAndDate_AndNormalizesFields()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        Assert.Equal("TEST-1", response.NationalNo);
        Assert.Equal("Amine", response.FirstName);
        Assert.Equal("Mohamed", response.SecondName);
        Assert.Equal("Ali", response.ThirdName);
        Assert.False(response.Gender);
        Assert.Equal(new DateOnly(1995, 6, 15), response.DateOfBirth);
        Assert.Null(response.Email);
        Assert.Null(response.ImagePath);
        Assert.Equal(DateTimeKind.Unspecified, Assert.Single(_people.People).DateOfBirth.Kind);
        Assert.Single(await _service.GetAllAsync(actingUserId: 7));
    }

    [Fact]
    public async Task Update_AllowsUnchangedNationalNumber()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        var request = Request();
        request.FirstName = "Sara";
        await _service.UpdateAsync(response.Id, request, actingUserId: 7);
        Assert.Equal("Sara", (await _service.GetByIdAsync(response.Id, actingUserId: 7)).FirstName);
    }

    [Fact]
    public async Task Create_RejectsDuplicateNationalNumber()
    {
        await _service.CreateAsync(Request(), actingUserId: 7);
        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Request(), actingUserId: 7));
        Assert.Single(_people.People);
    }

    [Fact]
    public async Task Create_RejectsUnknownCountry()
    {
        var request = Request();
        request.NationalityCountryId = 99;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, actingUserId: 7));
        Assert.Empty(_people.People);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Create_RejectsFutureAndMinimumDate(bool future)
    {
        var request = Request();
        request.DateOfBirth = future ? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1) : DateOnly.MinValue;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, actingUserId: 7));
        Assert.Empty(_people.People);
    }

    [Fact]
    public async Task FailedUpdate_DoesNotChangePerson()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        var request = Request();
        request.FirstName = "Changed";
        request.NationalityCountryId = 99;
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.UpdateAsync(response.Id, request, actingUserId: 7));
        Assert.Equal("Amine", (await _service.GetByIdAsync(response.Id, actingUserId: 7)).FirstName);
        Assert.Equal(1, _people.SaveCount);
    }

    [Fact]
    public async Task Delete_RemovesPerson_AndMissingOperationsThrowNotFound()
    {
        var response = await _service.CreateAsync(Request(), actingUserId: 7);
        await _service.DeleteAsync(response.Id, actingUserId: 7);
        Assert.Empty(await _service.GetAllAsync(actingUserId: 7));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(response.Id, actingUserId: 7));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(response.Id, Request(), actingUserId: 7));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(response.Id, actingUserId: 7));
    }
}
