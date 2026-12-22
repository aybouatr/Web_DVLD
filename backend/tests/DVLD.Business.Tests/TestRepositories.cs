using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Tests;

internal sealed class PersonTestRepository : IPersonRepository
{
    public List<Person> People { get; } = new();
    public int SaveCount { get; private set; }

    public Task<List<Person>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(People.OrderBy(p => p.Id).ToList());

    public Task<Person?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(People.SingleOrDefault(p => p.Id == id));

    public Task<Person?> GetByNationalNoAsync(string nationalNo, CancellationToken cancellationToken = default) =>
        Task.FromResult(People.SingleOrDefault(p => p.NationalNO == nationalNo));

    public Task<bool> NationalNoExistsAsync(string nationalNo, int? excludedPersonId = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(People.Any(p => p.NationalNO == nationalNo && p.Id != excludedPersonId));

    public Task<bool> CountryExistsAsync(int countryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(countryId == 1);

    public void Add(Person person)
    {
        person.Id = People.Count == 0 ? 1 : People.Max(p => p.Id) + 1;
        People.Add(person);
    }

    public void Remove(Person person) => People.Remove(person);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(++SaveCount);
}

internal sealed class UserTestRepository : IUserRepository
{
    public List<User> Users { get; } = new();
    public int SaveCount { get; private set; }

    public Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.OrderBy(u => u.Id).ToList());

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.SingleOrDefault(u => u.Id == id));

    public Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.SingleOrDefault(u => u.UserName == userName));

    public Task<bool> UserNameExistsAsync(string userName, int? excludedUserId = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Any(u => u.UserName == userName && u.Id != excludedUserId));

    public Task<bool> PersonHasUserAsync(int personId, int? excludedUserId = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.Any(u => u.PersonId == personId && u.Id != excludedUserId));

    public void Add(User user)
    {
        user.Id = Users.Count == 0 ? 1 : Users.Max(u => u.Id) + 1;
        Users.Add(user);
    }

    public void Remove(User user) => Users.Remove(user);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(++SaveCount);
}

internal sealed class ActivityLogTestRepository : IActivityLogRepository
{
    public List<ActivityLog> Activities { get; } = new();

    public void AddActivity(ActivityLog activity) => Activities.Add(activity);
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) => Task.FromResult(1);
}
