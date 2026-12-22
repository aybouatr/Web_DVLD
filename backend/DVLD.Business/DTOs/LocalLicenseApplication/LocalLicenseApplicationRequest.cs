using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Applicant and requested class for a local driving license application.</summary>
public class LocalLicenseApplicationRequest
{
    [Range(1, int.MaxValue)]
    public int ApplicantPersonId { get; set; }

    [Range(1, int.MaxValue)]
    public int LicenseClassId { get; set; }
}
