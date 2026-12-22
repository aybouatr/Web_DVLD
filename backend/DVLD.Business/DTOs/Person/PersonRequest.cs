using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

// POST and PUT accept the same fields. The ID always comes from the URL/database.
public class PersonRequest
{
    [Required, StringLength(20)]
    public string NationalNo { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string SecondName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string ThirdName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public DateOnly? DateOfBirth { get; set; }

    [Required, StringLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    public bool? Gender { get; set; } // true = male, false = female

    [EmailAddress, StringLength(50)]
    public string? Email { get; set; }

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int NationalityCountryId { get; set; }

    [StringLength(250)]
    public string? ImagePath { get; set; }
}
