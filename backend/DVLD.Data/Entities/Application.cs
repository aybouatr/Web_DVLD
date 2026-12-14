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

    public ApplicationType ApplicationType { get; set; } = null!;
}
