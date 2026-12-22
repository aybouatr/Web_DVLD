using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public enum StaffRole
{
    Admin = 1,
    Employee = 2
}

public class RegisterRequest
{
    [Required]
    public PersonRequest Person { get; set; } = null!;

    [Required, StringLength(40, MinimumLength = 3)]
    public string UserName { get; set; } = string.Empty;

    [Required, StringLength(72, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
