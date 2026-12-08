using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Mappings;
using DVLD.Data.Entities;
using DVLD.Data.Repositories; 

namespace DVLD.Business.Services;

public class PersonService : IPersonService
{
    private readonly IPersonRepository _personRepository;

    public PersonService(IPersonRepository personRepository)
    {
        _personRepository = personRepository;
    }

    public async Task<PersonResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var person = await FindPersonAsync(id, cancellationToken);
        return person.ToResponse();
    }

    public async Task<List<PersonResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var people = await _personRepository.GetAllAsync(cancellationToken);
        return people.Select(person => person.ToResponse()).ToList();
    }

    public async Task<PersonResponse> CreateAsync(PersonRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateBusinessRulesAsync(request, null, cancellationToken);

        var person = new Person();
        ApplyRequest(person, request);

        _personRepository.Add(person);
        await _personRepository.SaveChangesAsync(cancellationToken);

        return person.ToResponse();
    }

    public async Task UpdateAsync(int id, PersonRequest request, CancellationToken cancellationToken = default)
    {
        var person = await FindPersonAsync(id, cancellationToken);
        await ValidateBusinessRulesAsync(request, id, cancellationToken);

        // The repository loaded a tracked entity. EF detects these changes on save.
        ApplyRequest(person, request);
        await _personRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var person = await FindPersonAsync(id, cancellationToken);

        _personRepository.Remove(person);

        await _personRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Person> FindPersonAsync(int id, CancellationToken cancellationToken)
    {
        return await _personRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Person with ID {id} was not found."); 
    }

    private async Task ValidateBusinessRulesAsync(PersonRequest request, int? excludedPersonId, CancellationToken cancellationToken)
    {
        // DTO attributes validate the fields before the API calls this service.
        if (request.DateOfBirth == DateOnly.MinValue ||
            request.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new BusinessRuleException("Date of birth must be a valid date that is not in the future.");
        }

        if (await _personRepository.NationalNoExistsAsync(request.NationalNo.Trim(), excludedPersonId, cancellationToken))
        {
            throw new ConflictException("A person with this national number already exists.");
        }

        if (!await _personRepository.CountryExistsAsync(request.NationalityCountryId, cancellationToken))
        {
            throw new BusinessRuleException("The selected nationality country does not exist.");
        }
    }

    private static void ApplyRequest(Person person, PersonRequest request)
    {
        person.NationalNO = request.NationalNo.Trim();
        person.FirstName = request.FirstName.Trim();
        person.LastName = request.LastName.Trim();
        // PostgreSQL's existing timestamp column represents a date without a time zone.
        person.DateOfBirth = request.DateOfBirth!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        person.Address = request.Address.Trim();
        person.Gender = request.Gender!.Value;
        person.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        person.Phone = request.Phone.Trim();
        person.FK_NationalityCountry = request.NationalityCountryId;
        person.ImagePath = string.IsNullOrWhiteSpace(request.ImagePath) ? null : request.ImagePath.Trim();
    }

}
