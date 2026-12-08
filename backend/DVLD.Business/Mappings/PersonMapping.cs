using DVLD.Business.DTOs;
using DVLD.Data.Entities;

namespace DVLD.Business.Mappings;

internal static class PersonMapping
{
    public static PersonResponse ToResponse(this Person person)
    {
        return new PersonResponse
        {
            Id = person.Id,
            NationalNo = person.NationalNO,
            FirstName = person.FirstName,
            LastName = person.LastName,
            DateOfBirth = DateOnly.FromDateTime(person.DateOfBirth),
            Address = person.Address,
            Gender = person.Gender,
            Email = person.Email,
            Phone = person.Phone,
            NationalityCountryId = person.FK_NationalityCountry,
            ImagePath = person.ImagePath
        };
    }
}
