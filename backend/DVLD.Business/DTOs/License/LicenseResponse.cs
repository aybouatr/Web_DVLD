using DVLD.Data.Enums;

namespace DVLD.Business.DTOs;

/// <summary>License and holder details returned by the API.</summary>
public class LicenseResponse
{
    public int LicenseNumber { get; init; }
    public int DriverId { get; init; }
    public int ApplicationNumber { get; init; }
    public int ApplicantPersonId { get; init; }
    public string ApplicantNationalNo { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public DateOnly ApplicantDateOfBirth { get; init; }
    public string? ApplicantPhotoPath { get; init; }
    public int LicenseClassId { get; init; }
    public string LicenseClassName { get; init; } = string.Empty;
    public DateTimeOffset IssueDate { get; init; }
    public DateTimeOffset ExpirationDate { get; init; }
    public string? Notes { get; init; }
    public decimal PaidFees { get; init; }
    public bool IsActive { get; init; }
    public LicenseIssueReason IssueReason { get; init; }
    public int CreatedByUserId { get; init; }
}
