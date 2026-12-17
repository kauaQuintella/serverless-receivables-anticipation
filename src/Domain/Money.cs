namespace Domain;

// Value type (readonly record struct) gives automatic value equality without heap allocation.
// Explicit constructor + get-only Amount guarantees rounding always runs (a positional `init` property could be bypassed with `with`).
public readonly record struct Money
{
    private const int DecimalPlaces = 2;

    public decimal Amount { get; }

    // Accepts zero and negative values (ADR-0005); rounds once to cents using schoolbook half-up rounding (ADR-0008).
    public Money(decimal amount)
    {
        Amount = Math.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);
    }
}
