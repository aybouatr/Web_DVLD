namespace DVLD.Business.DTOs;

/// <summary>Fixed license-class requirements and fee.</summary>
public class LicenseClassResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public short MinimumAllowedAge { get; init; }
    public short ValidityYears { get; init; }
    public decimal Fees { get; init; }
}
