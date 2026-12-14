using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public class RefreshTokenRequest
{
    [Required, StringLength(64, MinimumLength = 64)]
    public string RefreshToken { get; set; } = string.Empty;
}
