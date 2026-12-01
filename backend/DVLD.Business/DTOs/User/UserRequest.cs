using DVLD.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public class UserRequest
{
    [Required]
    public int PersonId { get; set; }

    [Required, MaxLength(50)]
    public string UserName { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public bool IsActive { get; set; } = true;

    [Required]
    public Person Person { get; set; } = null!;

}
