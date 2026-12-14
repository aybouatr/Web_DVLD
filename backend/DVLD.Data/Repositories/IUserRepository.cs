using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IUserRepository
{
    Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default);
    Task<bool> UserNameExistsAsync(
        string userName,
        int? excludedUserId = null,
        CancellationToken cancellationToken = default);

    Task<bool> PersonHasUserAsync(
        int personId,
        int? excludedUserId = null,
        CancellationToken cancellationToken = default);

    void Add(User user);
    void Remove(User user);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

}
