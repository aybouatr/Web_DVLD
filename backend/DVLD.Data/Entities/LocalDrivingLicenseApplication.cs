namespace DVLD.Data.Entities;

public class LocalDrivingLicenseApplication
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public int LicenseClassId { get; set; }

    public Application Application { get; set; } = null!;
    public LicenseClass LicenseClass { get; set; } = null!;
}