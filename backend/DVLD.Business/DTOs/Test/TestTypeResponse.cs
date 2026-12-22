namespace DVLD.Business.DTOs;

/// <summary>Fixed test type and configured global or class-specific fees.</summary>
public class TestTypeResponse
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal? Fees { get; init; }
    public List<TestTypeClassFeeResponse> ClassFees { get; init; } = [];
}

/// <summary>Practical-test fee configured for one license class.</summary>
public class TestTypeClassFeeResponse
{
    public int LicenseClassId { get; init; }
    public decimal Fees { get; init; }
}
