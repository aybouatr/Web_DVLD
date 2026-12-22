using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IPersonDocumentRepository
{
    Task<List<PersonDocument>> GetByPersonIdAsync(
        int personId,
        CancellationToken cancellationToken = default);
    Task<PersonDocument?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> PersonExistsAsync(int personId, CancellationToken cancellationToken = default);
    void Add(PersonDocument document);
    void AddActivity(ActivityLog activity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
