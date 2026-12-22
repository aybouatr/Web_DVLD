namespace DVLD.Data.Entities;

public class Person
{
    public int Id { get; set; }
    public string NationalNO { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string SecondName { get; set; } = string.Empty;
    public string ThirdName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public bool Gender { get; set; } // true = male, false = female
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;
    public int FK_NationalityCountry { get; set; }
    public Country NationalityCountry { get; set; } = null!;

    public string? ImagePath { get; set; }

    public User? User { get; set; }
    public ICollection<PersonDocument> Documents { get; set; } = new List<PersonDocument>();
}
