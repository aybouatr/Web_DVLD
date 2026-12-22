using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IPersonRepository
{
    Task<List<Person>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Person?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Person?> GetByNationalNoAsync(string nationalNo, CancellationToken cancellationToken = default);
    Task<bool> NationalNoExistsAsync(
        string nationalNo,
        int? excludedPersonId = null,
        CancellationToken cancellationToken = default);
    Task<bool> CountryExistsAsync(int countryId, CancellationToken cancellationToken = default); 

    void Add(Person person);
    void Remove(Person person);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
