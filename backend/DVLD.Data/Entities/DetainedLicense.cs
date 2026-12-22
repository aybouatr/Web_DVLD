namespace DVLD.Data.Entities;

public class DetainedLicense
{
    public int Id { get; set; }
    public int LicenseId { get; set; }
    public DateTime DetainDate { get; set; }
    public decimal FineFees { get; set; }
    public string? Reason { get; set; }
    public int CreatedByUserId { get; set; }
    public bool IsReleased { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public int? ReleasedByUserId { get; set; }
    public int? ReleaseApplicationId { get; set; }

    public License License { get; set; } = null!;
}