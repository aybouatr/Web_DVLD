using DVLD.Data.Enums;

namespace DVLD.Business.DTOs;

public class ApplicationResponse
{
    public int Id { get; init; }
    public int ApplicantPersonId { get; init; }
    public DateTime ApplicationDate { get; init; }
    public int ApplicationTypeId { get; init; }
    public string ApplicationTypeTitle { get; init; } = string.Empty;
    public ApplicationStatus Status { get; init; }
    public DateTime LastStatusDate { get; init; }
    public decimal PaidFees { get; init; }
    public int CreatedByUserId { get; init; }
    public int? RelatedApplicationId { get; init; }
    public int? RelatedLicenseId { get; init; }
}
