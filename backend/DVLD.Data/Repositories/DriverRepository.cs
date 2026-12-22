using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class DriverRepository(DvldDbContext context) : IDriverRepository
{
    public Task<List<Driver>> GetAllAsync(
        string? nationalNo,
        CancellationToken cancellationToken = default)
    {
        var query = BuildDriverQuery();
        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(driver => driver.Person.NationalNO == nationalNo);
        }

        return query
            .OrderBy(driver => driver.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Driver?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        BuildDriverQuery().FirstOrDefaultAsync(driver => driver.Id == id, cancellationToken);

    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    private IQueryable<Driver> BuildDriverQuery() =>
        context.Drivers
            .AsNoTracking()
            .Include(driver => driver.Person)
            .Include(driver => driver.Licenses)
                .ThenInclude(license => license.LicenseClass);
}
