using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Editable age, validity, and fee values for a fixed license class.</summary>
public class LicenseClassRequest
{
    [Range(1, 120)]
    public short MinimumAllowedAge { get; init; }

    [Range(1, 100)]
    public short ValidityYears { get; init; }

    [Range(typeof(decimal), "0", "99999999.9999")]
    public decimal Fees { get; init; }
}
