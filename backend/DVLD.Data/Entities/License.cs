using DVLD.Data.Enums;

namespace DVLD.Data.Entities;

public class License
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public int DriverId { get; set; }
    public int LicenseClassId { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public string? Notes { get; set; }
    public decimal PaidFees { get; set; }
    public bool IsActive { get; set; }
    public LicenseIssueReason IssueReason { get; set; }
    public int CreatedByUserId { get; set; }

    public Driver Driver { get; set; } = null!;
    public LicenseClass LicenseClass { get; set; } = null!;
    public Application Application { get; set; } = null!;
}