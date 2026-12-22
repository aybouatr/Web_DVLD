using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class PersonRepository : IPersonRepository
{
    private readonly DvldDbContext _context;

    public PersonRepository(DvldDbContext context) 
    {
        _context = context;
    }

    public Task<List<Person>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _context.People
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Person?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.People
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken); 
    }

    public Task<Person?> GetByNationalNoAsync(string nationalNo, CancellationToken cancellationToken = default)
    {
        // Keep existing people tracked so adding a user does not insert them again.
        return _context.People
            .FirstOrDefaultAsync(p => p.NationalNO == nationalNo, cancellationToken);
    }

    public Task<bool> NationalNoExistsAsync(
        string nationalNo,
        int? excludedPersonId = null,
        CancellationToken cancellationToken = default)
    {
        return _context.People
            .AnyAsync(
                p => p.NationalNO == nationalNo &&
                     (!excludedPersonId.HasValue || p.Id != excludedPersonId.Value),
                cancellationToken);
    }

    public Task<bool> CountryExistsAsync(int countryId, CancellationToken cancellationToken = default)
    {
        return _context.Countries.AnyAsync(c => c.Id == countryId, cancellationToken);
    }

    public void Add(Person person)
    {
        _context.People.Add(person);
    }

    public void Remove(Person person)
    {
        _context.People.Remove(person);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

}
