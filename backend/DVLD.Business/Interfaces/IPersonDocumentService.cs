using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IPersonDocumentService
{
    Task<List<PersonDocumentResponse>> GetByPersonIdAsync(
        int personId,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<PersonDocumentResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<PersonDocumentResponse> CreateAsync(
        int personId,
        PersonDocumentRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<PersonDocumentResponse> ReviewAsync(
        int id,
        PersonDocumentReviewRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}
