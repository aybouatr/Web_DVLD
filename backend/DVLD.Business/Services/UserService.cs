using System.Text;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPersonRepository _personRepository;

    public UserService(IUserRepository userRepository, IPersonRepository personRepository)
    {
        _userRepository = userRepository;
        _personRepository = personRepository;
    }

    public async Task<List<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        return users.Select(ToResponse).ToList();
    }

    public async Task<UserResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        return ToResponse(user);
    }

    public async Task<UserResponse> CreateAsync(UserRequest request, CancellationToken cancellationToken = default)
    {
        var person = await ValidateBusinessRulesAsync(request, null, cancellationToken);
        var user = new User();
        ApplyRequest(user, request, person);

        _userRepository.Add(user);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    public async Task UpdateAsync(int id, UserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        var person = await ValidateBusinessRulesAsync(request, id, cancellationToken);

        ApplyRequest(user, request, person);
        await _userRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        _userRepository.Remove(user);
        await _userRepository.SaveChangesAsync(cancellationToken);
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
        // DTO attributes validate the fields before the API calls this service.
        // StringLength checks the original value; this rule checks the trimmed name.
        if (request.UserName.Trim().Length < 3)
        {
            throw new BusinessRuleException("Username must contain at least 3 characters after trimming.");
        }

        // BCrypt accepts at most 72 bytes; Unicode characters can use multiple bytes.
        if (Encoding.UTF8.GetByteCount(request.Password) > 72 || request.Password.Contains('\0'))
        {
            throw new BusinessRuleException("Password must be at most 72 UTF-8 bytes and cannot contain null characters.");
        }

        if (await _userRepository.UserNameExistsAsync(request.UserName.Trim(), excludedUserId, cancellationToken))
        {
            throw new ConflictException("A user with this username already exists.");
        }

        var person = await _personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new BusinessRuleException("The selected person does not exist.");

        if (await _userRepository.PersonHasUserAsync(request.PersonId, excludedUserId, cancellationToken))
        {
            throw new ConflictException("The selected person already has a user account.");
        }

        return person;
    }

    private static void ApplyRequest(User user, UserRequest request, Person person)
    {
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        user.PersonId = person.Id;
        user.Person = person;
        user.UserName = request.UserName.Trim();
        user.PasswordHash = passwordHash;
        user.IsActive = request.IsActive;
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            PersonId = user.PersonId,
            UserName = user.UserName,
            IsActive = user.IsActive,
            Person = user.Person.ToResponse()
        };
    }
}
