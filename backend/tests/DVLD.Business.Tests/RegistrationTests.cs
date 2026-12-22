using System.Text.Json;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Services;
using DVLD.Data.Entities;

namespace DVLD.Business.Tests;

public class RegistrationTests
{
    private readonly UserTestRepository _users = new();
    private readonly PersonTestRepository _people = new();
    private readonly ActivityLogTestRepository _activities = new();
    private readonly UserService _service;

    public RegistrationTests() =>
        _service = new UserService(_users, _people, _activities, TimeProvider.System);

    private static RegisterRequest Request() => new()
    {
        UserName = "  amine  ",
        Password = "Test-password-123",
        Person = new PersonRequest
        {
            NationalNo = "  TEST-1  ",
            FirstName = "  Amine  ",
            SecondName = "  Mohamed  ",
            ThirdName = "  Ali  ",
            LastName = "  Bennani  ",
            DateOfBirth = new DateOnly(1995, 6, 15),
            Address = "  10 Example Street  ",
            Gender = false,
            Email = "  amine@example.test  ",
            Phone = "  0612345678  ",
            NationalityCountryId = 1,
            ImagePath = "  "
        }
    };

    [Fact]
    public async Task Register_NewPerson_AttachesNormalizedDetailsAndHashesPassword()
    {
        var request = Request();
        request.IsActive = false;
        var response = await _service.RegisterAsync(request);
        var stored = Assert.Single(_users.Users);

        Assert.Equal("amine", response.UserName);
        Assert.Equal("Employee", response.Role);
        Assert.Equal("Employee", stored.Role);
        Assert.False(response.IsActive);
        Assert.Equal("TEST-1", response.Person.NationalNo);
        Assert.Equal("Amine", response.Person.FirstName);
        Assert.Equal("Mohamed", response.Person.SecondName);
        Assert.Equal("Ali", response.Person.ThirdName);
        Assert.Equal("Bennani", response.Person.LastName);
        Assert.Equal(new DateOnly(1995, 6, 15), response.Person.DateOfBirth);
        Assert.Equal("10 Example Street", response.Person.Address);
        Assert.False(response.Person.Gender);
        Assert.Equal("amine@example.test", response.Person.Email);
        Assert.Equal("0612345678", response.Person.Phone);
        Assert.Equal(1, response.Person.NationalityCountryId);
        Assert.Null(response.Person.ImagePath);
        Assert.Equal(DateTimeKind.Unspecified, stored.Person.DateOfBirth.Kind);
        Assert.True(BCrypt.Net.BCrypt.Verify(request.Password, stored.PasswordHash));
        Assert.DoesNotContain("password", JsonSerializer.Serialize(response), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, _users.SaveCount);
        Assert.Equal(0, _people.SaveCount);
    }

    [Fact]
    public async Task Register_ExistingPerson_ReusesIdWithoutOverwritingDetails()
    {
        var person = new Person
        {
            NationalNO = "TEST-1", FirstName = "Original", Address = "Original address",
            DateOfBirth = new DateTime(1990, 1, 1)
        };
        _people.Add(person);

        var response = await _service.RegisterAsync(Request());

        Assert.Equal(person.Id, response.PersonId);
        Assert.Equal(person.Id, response.Person.Id);
        Assert.Same(person, Assert.Single(_users.Users).Person);
        Assert.Equal("Original", response.Person.FirstName);
        Assert.Equal("Original address", response.Person.Address);
        Assert.Single(_people.People);
        Assert.Equal(1, _users.SaveCount);
        Assert.Equal(0, _people.SaveCount);
    }

    [Fact]
    public async Task Register_RejectsDuplicateUserName_BeforeAddingNewPerson()
    {
        _users.Add(new User { UserName = "amine" });

        await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(Request()));

        Assert.Single(_users.Users);
        Assert.Empty(_people.People);
        Assert.Equal(0, _users.SaveCount);
        Assert.Equal(0, _people.SaveCount);
    }

    [Fact]
    public async Task Register_RejectsExistingPersonWithAccount()
    {
        var person = new Person { NationalNO = "TEST-1", FirstName = "Original" };
        _people.Add(person);
        _users.Add(new User { PersonId = person.Id, Person = person, UserName = "another" });

        await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(Request()));

        Assert.Single(_users.Users);
        Assert.Single(_people.People);
        Assert.Equal("Original", person.FirstName);
        Assert.Equal(0, _users.SaveCount);
    }

    [Fact]
    public async Task Register_RejectsUnknownCountry_WithoutSaving()
    {
        var request = Request();
        request.Person.NationalityCountryId = 99;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RegisterAsync(request));

        Assert.Empty(_users.Users);
        Assert.Empty(_people.People);
        Assert.Equal(0, _users.SaveCount);
        Assert.Equal(0, _people.SaveCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Register_RejectsInvalidBirthDate_WithoutSaving(bool future)
    {
        var request = Request();
        request.Person.DateOfBirth = future ? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1) : DateOnly.MinValue;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RegisterAsync(request));

        Assert.Empty(_users.Users);
        Assert.Empty(_people.People);
        Assert.Equal(0, _users.SaveCount);
    }

    [Theory]
    [InlineData(" ab ", "Test-password-123")]
    [InlineData("amine", "password\0test")]
    [InlineData("amine", "ééééééééééééééééééééééééééééééééééééé")]
    public async Task Register_RejectsInvalidCredentials_WithoutSaving(string userName, string password)
    {
        var request = Request();
        request.UserName = userName;
        request.Password = password;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RegisterAsync(request));

        Assert.Empty(_users.Users);
        Assert.Empty(_people.People);
        Assert.Equal(0, _users.SaveCount);
    }
}
