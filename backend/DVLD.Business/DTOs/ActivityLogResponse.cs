namespace DVLD.Business.DTOs;

/// <summary>Represents an audited system action.</summary>
public sealed record ActivityLogResponse(
    int Id,
    int UserId,
    string Action,
    int? RecordId,
    DateTimeOffset OccurredAt);
