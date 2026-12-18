using Domain;

namespace Application;

public enum CreateAnticipationOutcome
{
    Created,
    AlreadyExists,
    Invalid
}

public sealed record CreateAnticipationRequestResult
{
    public CreateAnticipationOutcome Outcome { get; }
    public AnticipationRequest? Request { get; }
    public IReadOnlyList<ValidationError> Errors { get; }

    // Private constructor + static factories prevent inconsistent combinations like Created with a null Request (ADR-0024).
    private CreateAnticipationRequestResult(
        CreateAnticipationOutcome outcome,
        AnticipationRequest? request,
        IReadOnlyList<ValidationError> errors)
    {
        Outcome = outcome;
        Request = request;
        Errors = errors;
    }

    public static CreateAnticipationRequestResult Created(AnticipationRequest request) =>
        new(CreateAnticipationOutcome.Created, request, Array.Empty<ValidationError>());

    public static CreateAnticipationRequestResult AlreadyExists(AnticipationRequest request) =>
        new(CreateAnticipationOutcome.AlreadyExists, request, Array.Empty<ValidationError>());

    public static CreateAnticipationRequestResult Invalid(IReadOnlyList<ValidationError> errors) =>
        new(CreateAnticipationOutcome.Invalid, null, errors);
}
