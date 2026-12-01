using DVLD.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public class UserRequest
{
    [Required,Range(1, int.MaxValue)]
    public int PersonId { get; set; }

    [Required, MinLength(3),MaxLength(50)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public bool IsActive { get; set; } = true;

    [Required]
    public Person Person { get; set; } = null!;

}
