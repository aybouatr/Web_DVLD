namespace DVLD.Business.DTOs;

/// <summary>Driver details and the driver's license history.</summary>
public class DriverResponse
{
    public int DriverId { get; init; }
    public int PersonId { get; init; }
    public string NationalNo { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public DateTimeOffset CreatedDate { get; init; }
    public int CreatedByUserId { get; init; }
    public List<LicenseResponse> Licenses { get; init; } = new();
}
