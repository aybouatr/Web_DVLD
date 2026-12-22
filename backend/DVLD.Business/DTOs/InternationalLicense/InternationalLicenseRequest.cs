using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Issues an international license using an eligible class 3 license.</summary>
public class InternationalLicenseRequest
{
    [Range(1, int.MaxValue)]
    public int LicenseId { get; init; }
}

/// <summary>International license details and holder identity.</summary>
public class InternationalLicenseResponse
{
    public int Id { get; init; }
    public int ApplicationNumber { get; init; }
    public int DriverId { get; init; }
    public int DomesticLicenseId { get; init; }
    public string ApplicantNationalNo { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public DateTimeOffset IssueDate { get; init; }
    public DateTimeOffset ExpirationDate { get; init; }
    public bool IsActive { get; init; }
    public int CreatedByUserId { get; init; }
}

/// <summary>Configured validity period used for new international licenses.</summary>
public class InternationalLicenseSettingsResponse
{
    public int? ValidityYears { get; init; }
}

/// <summary>Sets the required validity period for future international licenses.</summary>
public class InternationalLicenseSettingsRequest
{
    [Range(1, 100)]
    public int ValidityYears { get; init; }
}
