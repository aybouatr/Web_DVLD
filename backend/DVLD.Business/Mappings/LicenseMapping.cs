using DVLD.Business.DTOs;
using DVLD.Data.Entities;

namespace DVLD.Business.Mappings;

internal static class LicenseMapping
{
    public static LicenseResponse ToResponse(License license, Person person)
    {
        return new LicenseResponse
        {
            LicenseNumber = license.Id,
            DriverId = license.DriverId,
            ApplicationNumber = license.ApplicationId,
            ApplicantPersonId = person.Id,
            ApplicantNationalNo = person.NationalNO,
            ApplicantName = person.FullName(),
            ApplicantDateOfBirth = DateOnly.FromDateTime(person.DateOfBirth),
            ApplicantPhotoPath = person.ImagePath,
            LicenseClassId = license.LicenseClassId,
            LicenseClassName = license.LicenseClass.Name,
            IssueDate = ToUtc(license.IssueDate),
            ExpirationDate = ToUtc(license.ExpirationDate),
            Notes = license.Notes,
            PaidFees = license.PaidFees,
            IsActive = license.IsActive,
            IssueReason = license.IssueReason,
            CreatedByUserId = license.CreatedByUserId
        };
    }

    private static DateTimeOffset ToUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
