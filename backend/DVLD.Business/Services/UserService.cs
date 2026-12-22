using System.Text;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Business.Validation;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPersonRepository _personRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly TimeProvider _timeProvider;

    public UserService(
        IUserRepository userRepository,
        IPersonRepository personRepository,
        IActivityLogRepository activityLogRepository,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _personRepository = personRepository;
        _activityLogRepository = activityLogRepository;
        _timeProvider = timeProvider;
    }

    public async Task<List<UserResponse>> GetAllAsync(
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        await RecordActivityAsync("Users.List", null, actingUserId, cancellationToken);
        return users.Select(ToResponse).ToList();
    }

    public async Task<UserResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        await RecordActivityAsync("Users.View", id, actingUserId, cancellationToken);
        return ToResponse(user);
    }

    public async Task<UserResponse> CreateAsync(
        UserRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var person = await ValidateBusinessRulesAsync(request, null, cancellationToken);
        var user = new User();
        ApplyRequest(user, request.UserName, request.Password, request.IsActive, request.Role, person);

        _userRepository.Add(user);
        await _userRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Users.Create", user.Id, actingUserId, cancellationToken);

        return ToResponse(user);
    }

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateAccountAsync(request.UserName, request.Password, null, cancellationToken);

        var person = await _personRepository.GetByNationalNoAsync(request.Person.NationalNo.Trim(), cancellationToken);
        if (person is not null)
        {
            if (await _userRepository.PersonHasUserAsync(person.Id, null, cancellationToken))
            {
                throw new ConflictException("The selected person already has a user account.");
            }
        }
        else
        {
            await PersonRequestValidator.ValidateAsync(request.Person, _personRepository, null, cancellationToken);
            person = new Person();
            person.ApplyRequest(request.Person);
        }

        var user = new User();
        ApplyRequest(user, request.UserName, request.Password, request.IsActive, nameof(StaffRole.Employee), person);

        // EF inserts a new Person through the navigation property and saves both atomically.
        _userRepository.Add(user);
        await _userRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Users.Register", user.Id, user.Id, cancellationToken);

        return ToResponse(user);
    }

    public async Task UpdateAsync(
        int id,
        UserRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        var person = await ValidateBusinessRulesAsync(request, id, cancellationToken);

        ApplyRequest(user, request.UserName, request.Password, request.IsActive, request.Role, person);
        await _userRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Users.Update", id, actingUserId, cancellationToken);
    }

    public async Task DeleteAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        _userRepository.Remove(user);
        await _userRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("Users.Delete", id, actingUserId, cancellationToken);
    }

    private async Task<User> FindUserAsync(int id, CancellationToken cancellationToken)
    {
        return await _userRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User with ID {id} was not found.");
    }

    private async Task<Person> ValidateBusinessRulesAsync(
        UserRequest request,
        int? excludedUserId,
        CancellationToken cancellationToken)
    {
        await ValidateAccountAsync(request.UserName, request.Password, excludedUserId, cancellationToken);

        var person = await _personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new BusinessRuleException("The selected person does not exist.");

        if (await _userRepository.PersonHasUserAsync(request.PersonId, excludedUserId, cancellationToken))
        {
            throw new ConflictException("The selected person already has a user account.");
        }

        if (!Enum.TryParse<StaffRole>(request.Role, true, out var role) || !Enum.IsDefined(role))
        {
            throw new BusinessRuleException("The selected user role is invalid.");
        }

        return person;
    }

    private async Task ValidateAccountAsync(string userName, string password, int? excludedUserId,
        CancellationToken cancellationToken)
    {
        if (userName.Trim().Length < 3)
        {
            throw new BusinessRuleException("Username must contain at least 3 characters after trimming.");
        }

        // BCrypt accepts at most 72 bytes; Unicode characters can use multiple bytes.
        if (Encoding.UTF8.GetByteCount(password) > 72 || password.Contains('\0'))
        {
            throw new BusinessRuleException("Password must be at most 72 UTF-8 bytes and cannot contain null characters.");
        }

        if (await _userRepository.UserNameExistsAsync(userName.Trim(), excludedUserId, cancellationToken))
        {
            throw new ConflictException("A user with this username already exists.");
        }
    }

    private static void ApplyRequest(
        User user,
        string userName,
        string password,
        bool isActive,
        string role,
        Person person)
    {
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
        user.PersonId = person.Id;
        user.Person = person;
        user.UserName = userName.Trim();
        user.PasswordHash = passwordHash; 
        user.IsActive = isActive;
        user.Role = Enum.Parse<StaffRole>(role, true).ToString();
    }

    private async Task RecordActivityAsync(
        string action,
        int? recordId,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        _activityLogRepository.AddActivity(new ActivityLog
        {
            UserId = actingUserId,
            Action = action,
            RecordId = recordId,
            OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
        });
        await _activityLogRepository.SaveChangesAsync(cancellationToken);
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            PersonId = user.PersonId,
            UserName = user.UserName,
            Role = user.Role,
            IsActive = user.IsActive,
            Person = user.Person.ToResponse()
        };
    }
}
