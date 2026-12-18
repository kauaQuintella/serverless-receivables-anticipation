using Domain;

namespace Application;

public sealed class CreateAnticipationRequestService
{
    private readonly IRequestRepository _repository;
    private readonly IRequestPublisher _publisher;
    private readonly IClock _clock;
    private readonly AnticipationOptions _options;

    public CreateAnticipationRequestService(
        IRequestRepository repository,
        IRequestPublisher publisher,
        IClock clock,
        AnticipationOptions options)
    {
        _repository = repository;
        _publisher = publisher;
        _clock = clock;
        _options = options;
    }

    public async Task<CreateAnticipationRequestResult> HandleAsync(
        CreateAnticipationRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        // Read UtcNow once so createdAt and today always come from the same instant (ADR-0021).
        DateTimeOffset createdAt = _clock.UtcNow;
        DateOnly today = DateOnly.FromDateTime(createdAt.UtcDateTime);

        var faceValue = new Money(command.FaceValue);
        IReadOnlyList<ValidationError> errors = AnticipationRequest.Validate(
            command.SellerId,
            command.ReceivableId,
            faceValue,
            command.DueDate,
            today);

        if (errors.Count > 0)
        {
            return CreateAnticipationRequestResult.Invalid(errors);
        }

        var request = AnticipationRequest.Create(
            command.SellerId,
            command.ReceivableId,
            faceValue,
            command.DueDate,
            _options.MonthlyRate,
            today,
            createdAt);

        // TryAddAsync enforces idempotency atomically; avoid "GetAsync then AddAsync" to prevent races (ADR-0017).
        bool created = await _repository.TryAddAsync(request, cancellationToken);
        if (!created)
        {
            AnticipationRequest? existing = await _repository.GetAsync(
                request.SellerId,
                request.ReceivableId,
                cancellationToken);

            // Fail loudly if the repository reported an existing item that cannot be loaded (ADR-0017).
            if (existing is null)
            {
                throw new InvalidOperationException(
                    $"Anticipation request for seller '{request.SellerId}' and receivable '{request.ReceivableId}' already exists, but could not be retrieved.");
            }

            return CreateAnticipationRequestResult.AlreadyExists(existing);
        }

        // Save before publishing; if publishing fails, let the exception propagate without deleting (ADR-0019).
        await _publisher.PublishAsync(request.SellerId, request.ReceivableId, cancellationToken);

        return CreateAnticipationRequestResult.Created(request);
    }
}
