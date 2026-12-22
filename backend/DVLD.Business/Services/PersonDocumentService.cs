using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public class PersonDocumentService(
    IPersonDocumentRepository repository,
    TimeProvider timeProvider) : IPersonDocumentService
{
    public async Task<List<PersonDocumentResponse>> GetByPersonIdAsync(
        int personId,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await repository.PersonExistsAsync(personId, cancellationToken))
        {
            throw new NotFoundException($"Person {personId} was not found.");
        }

        var documents = await repository.GetByPersonIdAsync(personId, cancellationToken);
        await RecordActivityAsync("PersonDocuments.List", personId, actingUserId, cancellationToken);
        return documents.Select(ToResponse).ToList();
    }

    public async Task<PersonDocumentResponse> CreateAsync(
        int personId,
        PersonDocumentRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await repository.PersonExistsAsync(personId, cancellationToken))
        {
            throw new NotFoundException($"Person {personId} was not found.");
        }

        if (!Enum.TryParse<PersonDocumentType>(request.DocumentType, true, out var documentType)
            || !Enum.IsDefined(documentType))
        {
            throw new BusinessRuleException("The selected document type is invalid.");
        }

        var document = new PersonDocument
        {
            PersonId = personId,
            DocumentType = documentType,
            DocumentReference = request.DocumentReference.Trim(),
            ReviewStatus = DocumentReviewStatus.Pending,
            SubmittedAt = timeProvider.GetUtcNow().UtcDateTime,
            SubmittedByUserId = actingUserId
        };
        repository.Add(document);
        await repository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("PersonDocuments.Create", document.Id, actingUserId, cancellationToken);
        return ToResponse(document);
    }

    public async Task<PersonDocumentResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var document = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Person document {id} was not found.");
        await RecordActivityAsync("PersonDocuments.View", id, actingUserId, cancellationToken);
        return ToResponse(document);
    }

    public async Task<PersonDocumentResponse> ReviewAsync(
        int id,
        PersonDocumentReviewRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var document = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Person document {id} was not found.");
        if (!Enum.TryParse<DocumentReviewStatus>(request.ReviewStatus, true, out var reviewStatus)
            || reviewStatus is not (DocumentReviewStatus.Verified or DocumentReviewStatus.Rejected))
        {
            throw new BusinessRuleException("A document can only be verified or rejected.");
        }

        document.ReviewStatus = reviewStatus;
        document.ReviewNotes = string.IsNullOrWhiteSpace(request.ReviewNotes)
            ? null
            : request.ReviewNotes.Trim();
        document.ReviewedAt = timeProvider.GetUtcNow().UtcDateTime;
        document.ReviewedByUserId = actingUserId;
        await repository.SaveChangesAsync(cancellationToken);
        await RecordActivityAsync("PersonDocuments.Review", id, actingUserId, cancellationToken);
        return ToResponse(document);
    }

    private async Task RecordActivityAsync(
        string action,
        int? recordId,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        repository.AddActivity(new ActivityLog
        {
            UserId = actingUserId,
            Action = action,
            RecordId = recordId,
            OccurredAt = timeProvider.GetUtcNow().UtcDateTime
        });
        await repository.SaveChangesAsync(cancellationToken);
    }

    private static PersonDocumentResponse ToResponse(PersonDocument document) => new()
    {
        Id = document.Id,
        PersonId = document.PersonId,
        DocumentType = document.DocumentType.ToString(),
        DocumentReference = document.DocumentReference,
        ReviewStatus = document.ReviewStatus.ToString(),
        ReviewNotes = document.ReviewNotes,
        SubmittedAt = new DateTimeOffset(DateTime.SpecifyKind(document.SubmittedAt, DateTimeKind.Utc)),
        SubmittedByUserId = document.SubmittedByUserId,
        ReviewedAt = document.ReviewedAt is null
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(document.ReviewedAt.Value, DateTimeKind.Utc)),
        ReviewedByUserId = document.ReviewedByUserId
    };
}
