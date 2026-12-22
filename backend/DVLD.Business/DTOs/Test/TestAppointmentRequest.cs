using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Books the next eligible test for a local license application.</summary>
public class TestAppointmentRequest
{
    [Range(1, int.MaxValue)]
    public int ApplicationNumber { get; init; }

    [Range(1, 3)]
    public int TestTypeId { get; init; }

    [Range(1, int.MaxValue)]
    public int? FailedTestId { get; init; }

    public DateTimeOffset AppointmentDate { get; init; }
}

/// <summary>Test appointment details and applicant identity.</summary>
public class TestAppointmentResponse
{
    public int Id { get; init; }
    public int ApplicationNumber { get; init; }
    public int? LocalApplicationId { get; init; }
    public int TestTypeId { get; init; }
    public string TestTypeTitle { get; init; } = string.Empty;
    public string ApplicantNationalNo { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public int LicenseClassId { get; init; }
    public DateTimeOffset AppointmentDate { get; init; }
    public decimal PaidFees { get; init; }
    public bool IsLocked { get; init; }
    public int? RetakeApplicationNumber { get; init; }
    public bool HasResult { get; init; }
}
