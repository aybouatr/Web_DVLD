using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public class UserRequest
{
    [Range(1, int.MaxValue)]
    public int PersonId { get; set; }

    [Required, StringLength(40, MinimumLength = 3)]
    public string UserName { get; set; } = string.Empty;

    [Required, StringLength(72, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
