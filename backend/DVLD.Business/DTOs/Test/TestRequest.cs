using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

/// <summary>Records the pass/fail result for a booked appointment.</summary>
public class TestRequest
{
    [Range(1, int.MaxValue)]
    public int TestAppointmentId { get; init; }

    [Required]
    public bool? Result { get; init; }

    [Range(0, 100)]
    public short? Score { get; init; }

    [MaxLength(500)]
    public string? Notes { get; init; }
}

/// <summary>Test result and related appointment details.</summary>
public class TestResponse
{
    public int Id { get; init; }
    public int TestAppointmentId { get; init; }
    public int ApplicationNumber { get; init; }
    public int TestTypeId { get; init; }
    public string TestTypeTitle { get; init; } = string.Empty;
    public string ApplicantNationalNo { get; init; } = string.Empty;
    public string ApplicantName { get; init; } = string.Empty;
    public DateTimeOffset AppointmentDate { get; init; }
    public bool Result { get; init; }
    public short? Score { get; init; }
    public string? Notes { get; init; }
    public int CreatedByUserId { get; init; }
}
