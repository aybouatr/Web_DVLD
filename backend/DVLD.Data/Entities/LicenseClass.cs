namespace DVLD.Data.Entities;

public class LicenseClass
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short MinimumAllowedAge { get; set; }
    public short DefaultValidityLength { get; set; }
    public decimal Fees { get; set; }
}