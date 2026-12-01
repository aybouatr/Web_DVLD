using DVLD.Data.Entities;
using DVLD.Business.DTOs;
using DVLD.Business.Interfaces;
using DVLD.Data.Repositories;
using DVLD.Business.Exceptions;


namespace DVLD.Business.Services;



public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    private  UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            PersonId = user.PersonId,
            UserName = user.UserName,
            IsActive = user.IsActive
        };
    }


    private async Task ValidateAsync(UserRequest request, int? id, CancellationToken cancellationToken)
    {
        // Implement validation logic here
        // For example, check if the username is unique, etc.
    }

    private void ApplyRequest(User user, UserRequest request)
    {
        // user.PersonId = request.PersonId;
        // user.UserName = request.UserName;
        // user.IsActive = request.IsActive;                                             
    }

    public async Task<UserResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        return ToResponse(user);
    }

  

    public async Task<UserResponse> CreateAsync(UserRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateAsync(request, null, cancellationToken);

        var user = new User();
        ApplyRequest(user, request);

        _userRepository.Add(user);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    public async Task UpdateAsync(int id, UserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(id, cancellationToken);
        await ValidateAsync(request, id, cancellationToken);

        // The repository loaded a tracked entity. EF detects these changes on save.
        ApplyRequest(user, request);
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
}
