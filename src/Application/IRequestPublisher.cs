namespace Application;

public interface IRequestPublisher
{
    // Sends only the composite key so the async worker reads the current item from storage (ADR-0020).
    Task PublishAsync(string sellerId, string receivableId, CancellationToken cancellationToken = default);
}
