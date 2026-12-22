namespace DVLD.Data.Entities;

public class TestAppointment
{
    public int Id { get; set; }
    public int TestTypeId { get; set; }
    public int ApplicationId { get; set; }
    public int? LocalDrivingLicenseApplicationId { get; set; }
    public DateTime AppointmentDate { get; set; }
    public decimal PaidFees { get; set; }
    public int CreatedByUserId { get; set; }
    public bool IsLocked { get; set; }
    public int? RetakeTestApplicationId { get; set; }

    public TestType TestType { get; set; } = null!;
    public Application Application { get; set; } = null!;
    public LocalDrivingLicenseApplication? LocalDrivingLicenseApplication { get; set; }
    public Application? RetakeTestApplication { get; set; }
    public ICollection<Test> Tests { get; set; } = new List<Test>();
}