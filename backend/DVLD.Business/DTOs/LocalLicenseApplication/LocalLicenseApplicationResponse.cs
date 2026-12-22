using DVLD.Data.Enums;

namespace DVLD.Business.DTOs;

/// <summary>Local license application details returned by the API.</summary>
public class LocalLicenseApplicationResponse
{
    public int Id { get; init; }
    public int ApplicationNumber { get; init; }
    public int ApplicantPersonId { get; init; }
    public string ApplicantNationalNo { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public int LicenseClassId { get; init; }
    public string LicenseClassName { get; init; } = string.Empty;
    public DateTimeOffset ApplicationDate { get; init; }
    public int ApplicationTypeId { get; init; }
    public string ApplicationTypeTitle { get; init; } = string.Empty;
    public ApplicationStatus Status { get; init; }
    public DateTimeOffset LastStatusDate { get; init; }
    public decimal PaidFees { get; init; }
    public int CreatedByUserId { get; init; }
}
