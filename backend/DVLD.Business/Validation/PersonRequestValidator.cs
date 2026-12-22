using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Data.Repositories;

namespace DVLD.Business.Validation;

internal static class PersonRequestValidator
{
    public static async Task ValidateAsync(PersonRequest request, IPersonRepository people,
        int? excludedPersonId, CancellationToken cancellationToken)
    {
        // DTO attributes validate required fields before the API calls the service.
        if (request.DateOfBirth == DateOnly.MinValue ||
            request.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new BusinessRuleException("Date of birth must be a valid date that is not in the future.");
        }

        if (await people.NationalNoExistsAsync(request.NationalNo.Trim(), excludedPersonId, cancellationToken))
        {
            throw new ConflictException("A person with this national number already exists.");
        }

        if (!await people.CountryExistsAsync(request.NationalityCountryId, cancellationToken))
        {
            throw new BusinessRuleException("The selected nationality country does not exist.");
        }
    }
}
