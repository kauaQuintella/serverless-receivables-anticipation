using Domain;

namespace Application;

public interface IRequestRepository
{
    // Atomic conditional save: returns true if saved, false if (sellerId, receivableId) already exists (ADR-0017).
    Task<bool> TryAddAsync(AnticipationRequest request, CancellationToken cancellationToken = default);

    Task<AnticipationRequest?> GetAsync(string sellerId, string receivableId, CancellationToken cancellationToken = default);

    // Atomic conditional status update: returns true if changed from PENDING, false if already finalized (ADR-0025).
    Task<bool> TryUpdateStatusAsync(
        string sellerId,
        string receivableId,
        AnticipationStatus newStatus,
        CancellationToken cancellationToken = default);
}
