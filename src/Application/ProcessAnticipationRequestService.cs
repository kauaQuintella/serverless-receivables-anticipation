using Domain;

namespace Application;

public sealed class ProcessAnticipationRequestService
{
    private readonly IRequestRepository _repository;
    private readonly IClock _clock;

    public ProcessAnticipationRequestService(IRequestRepository repository, IClock clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<ProcessAnticipationRequestResult> HandleAsync(
        ProcessAnticipationRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        // Read UtcNow once so "today" is consistent for this processing attempt (ADR-0021).
        DateOnly today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

        AnticipationRequest? request = await _repository.GetAsync(
            command.SellerId,
            command.ReceivableId,
            cancellationToken);

        // Missing request is an unexpected error so SQS retries and routes to the DLQ (ADR-0026).
        if (request is null)
        {
            throw new InvalidOperationException(
                $"Anticipation request for seller '{command.SellerId}' and receivable '{command.ReceivableId}' was not found.");
        }

        // Process returns false when status is not PENDING; avoid calling the repository (ADR-0013).
        if (!request.Process(today))
        {
            return ProcessAnticipationRequestResult.AlreadyProcessed();
        }

        // Conditional update protects against concurrent workers processing the same message (ADR-0025, ADR-0027).
        bool updated = await _repository.TryUpdateStatusAsync(
            request.SellerId,
            request.ReceivableId,
            request.Status,
            cancellationToken);

        if (!updated)
        {
            return ProcessAnticipationRequestResult.AlreadyProcessed();
        }

        return request.Status == AnticipationStatus.Approved
            ? ProcessAnticipationRequestResult.Approved()
            : ProcessAnticipationRequestResult.Rejected();
    }
}
