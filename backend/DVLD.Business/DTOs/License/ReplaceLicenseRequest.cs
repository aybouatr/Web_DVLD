using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Provides the replacement reason and confirms surrender of a damaged license.</summary>
public sealed class ReplaceLicenseRequest
{
    [Required]
    [RegularExpression("^(?i:Lost|Damaged)$")]
    public string Reason { get; set; } = string.Empty;

    public bool LicenseSurrendered { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}
