using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Optional notes to store when issuing the license for an application.</summary>
public class IssueLicenseRequest
{
    [MaxLength(500)]
    public string? Notes { get; set; }
}
