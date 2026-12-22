namespace DVLD.Business.DTOs;

public class PersonResponse
{
    public int Id { get; init; }
    public string NationalNo { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string SecondName { get; init; } = string.Empty;
    public string ThirdName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string Address { get; init; } = string.Empty;
    public bool Gender { get; init; }
    public string? Email { get; init; }
    public string Phone { get; init; } = string.Empty;
    public int NationalityCountryId { get; init; }
    public string? ImagePath { get; init; }
}
