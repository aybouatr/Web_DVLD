using DVLD.Data.Enums;

namespace DVLD.Data.Entities;

public class Application
{
    public int Id { get; set; }
    public int ApplicantPersonId { get; set; }
    public DateTime ApplicationDate { get; set; }
    public int ApplicationTypeId { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.New;
    public DateTime LastStatusDate { get; set; }
    public decimal PaidFees { get; set; }
    public int CreatedByUserId { get; set; }
    public int? RelatedApplicationId { get; set; }
    public int? RelatedLicenseId { get; set; }

    public Person ApplicantPerson { get; set; } = null!;
    public ApplicationType ApplicationType { get; set; } = null!;
    public LocalDrivingLicenseApplication? LocalDrivingLicenseApplication { get; set; }
    public Application? RelatedApplication { get; set; }
    public ICollection<Application> RelatedApplications { get; set; } = new List<Application>();
    public License? RelatedLicense { get; set; }
}
