using DVLD.Data.Enums;

namespace DVLD.Data.Entities;

public class PersonDocument
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public PersonDocumentType DocumentType { get; set; }
    public string DocumentReference { get; set; } = string.Empty;
    public DocumentReviewStatus ReviewStatus { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTime SubmittedAt { get; set; }
    public int SubmittedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedByUserId { get; set; }

    public Person Person { get; set; } = null!;
}
