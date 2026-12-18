using Domain;

namespace Application;

public interface IRequestRepository
{
    // Atomic conditional save: returns true if saved, false if (sellerId, receivableId) already exists (ADR-0017).
    Task<bool> TryAddAsync(AnticipationRequest request, CancellationToken cancellationToken = default);

    Task<AnticipationRequest?> GetAsync(string sellerId, string receivableId, CancellationToken cancellationToken = default);
}
