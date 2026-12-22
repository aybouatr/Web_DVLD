using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class PersonDocumentRepository(DvldDbContext context) : IPersonDocumentRepository
{
    public Task<List<PersonDocument>> GetByPersonIdAsync(
        int personId,
        CancellationToken cancellationToken = default) =>
        context.PersonDocuments
            .AsNoTracking()
            .Where(document => document.PersonId == personId)
            .OrderByDescending(document => document.SubmittedAt)
            .ThenByDescending(document => document.Id)
            .ToListAsync(cancellationToken);

    public Task<PersonDocument?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.PersonDocuments.FirstOrDefaultAsync(document => document.Id == id, cancellationToken);

    public Task<bool> PersonExistsAsync(int personId, CancellationToken cancellationToken = default) =>
        context.People.AnyAsync(person => person.Id == personId, cancellationToken);

    public void Add(PersonDocument document) => context.PersonDocuments.Add(document);
    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
