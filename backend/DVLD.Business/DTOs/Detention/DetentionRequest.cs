using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Detains a license with the assessed fine and reason.</summary>
public class DetentionRequest
{
    [Range(1, int.MaxValue)]
    public int LicenseId { get; init; }

    [Range(typeof(decimal), "0.01", "99999999.9999")]
    public decimal FineFees { get; init; }

    [Required, MaxLength(500)]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>Detention record, including release and holder details.</summary>
public class DetentionResponse
{
    public int Id { get; init; }
    public int LicenseId { get; init; }
    public int DriverId { get; init; }
    public string ApplicantNationalNo { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public DateTimeOffset DetainDate { get; init; }
    public decimal FineFees { get; init; }
    public string? Reason { get; init; }
    public bool IsReleased { get; init; }
    public DateTimeOffset? ReleaseDate { get; init; }
    public int? ReleaseApplicationNumber { get; init; }
    public int CreatedByUserId { get; init; }
    public int? ReleasedByUserId { get; init; }
}
