using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Business.Validation;
using DVLD.Data.Entities;
using DVLD.Data.Repositories; 

namespace DVLD.Business.Services;

public class PersonService : IPersonService
{
    private readonly IPersonRepository _personRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly TimeProvider _timeProvider;

    public PersonService(
        IPersonRepository personRepository,
        IActivityLogRepository activityLogRepository,
        TimeProvider timeProvider)
    {
        _personRepository = personRepository;
        _activityLogRepository = activityLogRepository;
        _timeProvider = timeProvider;
    }

    public async Task<PersonResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var person = await FindPersonAsync(id, cancellationToken);
        await RecordActivityAsync("People.View", id, actingUserId, cancellationToken);
        return person.ToResponse();
    }

    public async Task<List<PersonResponse>> GetAllAsync(
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var people = await _personRepository.GetAllAsync(cancellationToken);
        await RecordActivityAsync("People.List", null, actingUserId, cancellationToken);
        return people.Select(person => person.ToResponse()).ToList();
    }

    public async Task<PersonResponse> CreateAsync(
        PersonRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        await PersonRequestValidator.ValidateAsync(request, _personRepository, null, cancellationToken);

        var person = new Person();
        person.ApplyRequest(request);

        _personRepository.Add(person);
        await _personRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("People.Create", person.Id, actingUserId, cancellationToken);

        return person.ToResponse();
    }

    public async Task UpdateAsync(
        int id,
        PersonRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var person = await FindPersonAsync(id, cancellationToken);
        await PersonRequestValidator.ValidateAsync(request, _personRepository, id, cancellationToken);

        // The repository loaded a tracked entity. EF detects these changes on save.
        person.ApplyRequest(request);
        await _personRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("People.Update", id, actingUserId, cancellationToken);
    }

    public async Task DeleteAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var person = await FindPersonAsync(id, cancellationToken);

        _personRepository.Remove(person);

        await _personRepository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("People.Delete", id, actingUserId, cancellationToken);
    }

    private async Task<Person> FindPersonAsync(int id, CancellationToken cancellationToken)
    {
        return await _personRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Person with ID {id} was not found."); 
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
}
