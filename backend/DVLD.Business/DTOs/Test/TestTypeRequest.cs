using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Fee update for a fixed vision or theory test type.</summary>
public class TestTypeRequest
{
    [Range(typeof(decimal), "0", "99999999.9999")]
    public decimal Fees { get; init; }
}

/// <summary>Fee update for a practical test and selected license class.</summary>
public class TestTypeClassFeeRequest
{
    [Range(typeof(decimal), "0", "99999999.9999")]
    public decimal Fees { get; init; }
}
