using DVLD.Business.DTOs;
using DVLD.Data.Entities;

namespace DVLD.Business.Mappings;

internal static class PersonMapping
{
    public static void ApplyRequest(this Person person, PersonRequest request)
    {
        person.NationalNO = request.NationalNo.Trim();
        person.FirstName = request.FirstName.Trim();
        person.SecondName = request.SecondName.Trim();
        person.ThirdName = request.ThirdName.Trim();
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

    public static PersonResponse ToResponse(this Person person)
    {
        return new PersonResponse
        {
            Id = person.Id,
            NationalNo = person.NationalNO,
            FirstName = person.FirstName,
            SecondName = person.SecondName,
            ThirdName = person.ThirdName,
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

    public static string FullName(this Person person) =>
        string.Join(" ", new[]
        {
            person.FirstName,
            person.SecondName,
            person.ThirdName,
            person.LastName
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
}
