using System.ComponentModel.DataAnnotations;

namespace DVLD.Business.DTOs;

public class PersonDocumentRequest
{
    [Required, RegularExpression("^(NationalIdentity|Passport|TrainingCertificate)$")]
    public string DocumentType { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string DocumentReference { get; set; } = string.Empty;

}

public class PersonDocumentReviewRequest
{
    [Required, RegularExpression("^(Verified|Rejected)$")]
    public string ReviewStatus { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ReviewNotes { get; set; }
}

public class PersonDocumentResponse
{
    public int Id { get; init; }
    public int PersonId { get; init; }
    public string DocumentType { get; init; } = string.Empty;
    public string DocumentReference { get; init; } = string.Empty;
    public string ReviewStatus { get; init; } = string.Empty;
    public string? ReviewNotes { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
    public int SubmittedByUserId { get; init; }
    public DateTimeOffset? ReviewedAt { get; init; }
    public int? ReviewedByUserId { get; init; }
}
