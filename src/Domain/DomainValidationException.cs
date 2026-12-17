namespace Domain;

public sealed class DomainValidationException : Exception
{
    public IReadOnlyList<ValidationError> Errors { get; }

    // Join enum names instead of sentences so no presentation wording lives in the Domain layer (ADR-0016).
    public DomainValidationException(IReadOnlyList<ValidationError> errors)
        : base(string.Join(", ", errors))
    {
        Errors = errors;
    }
}
