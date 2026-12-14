using System.ComponentModel.DataAnnotations;
using DVLD.Data.Enums;

namespace DVLD.Business.DTOs;

public class ApplicationRequest
{
    [Range(1, int.MaxValue)]
    public int ApplicantPersonId { get; set; }

    [Range(1, int.MaxValue)]
    public int ApplicationTypeId { get; set; }

    [Range(1, int.MaxValue)]
    public int CreatedByUserId { get; set; }

    [EnumDataType(typeof(ApplicationStatus))]
    public ApplicationStatus Status { get; set; } = ApplicationStatus.New;
}
