namespace Domain;

public sealed class AnticipationRequest
{
    public const int MaxTermInDays = 180;

    public string SellerId { get; private set; }
    public string ReceivableId { get; private set; }
    public Money FaceValue { get; private set; }
    public DateOnly DueDate { get; private set; }
    public AnticipationStatus Status { get; private set; }
    public Money Discount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private AnticipationRequest(
        string sellerId,
        string receivableId,
        Money faceValue,
        DateOnly dueDate,
        AnticipationStatus status,
        Money discount,
        DateTimeOffset createdAt)
    {
        SellerId = sellerId;
        ReceivableId = receivableId;
        FaceValue = faceValue;
        DueDate = dueDate;
        Status = status;
        Discount = discount;
        CreatedAt = createdAt;
    }

    // Collects every failing rule in one pass so callers and tests see all errors together (ADR-0011).
    public static IReadOnlyList<ValidationError> Validate(
        string? sellerId,
        string? receivableId,
        Money faceValue,
        DateOnly dueDate,
        DateOnly today)
    {
        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(sellerId))
        {
            errors.Add(ValidationError.SellerIdRequired);
        }

        if (string.IsNullOrWhiteSpace(receivableId))
        {
            errors.Add(ValidationError.ReceivableIdRequired);
        }

        if (faceValue.Amount <= 0m)
        {
            errors.Add(ValidationError.FaceValueNotPositive);
        }

        // DayNumber difference avoids time-of-day and time zone bugs (ADR-0012).
        int daysToDue = dueDate.DayNumber - today.DayNumber;
        if (daysToDue < 0)
        {
            errors.Add(ValidationError.DueDateInThePast);
        }
        else if (daysToDue > MaxTermInDays)
        {
            errors.Add(ValidationError.TermTooLong);
        }

        return errors;
    }

    public static AnticipationRequest Create(
        string? sellerId,
        string? receivableId,
        Money faceValue,
        DateOnly dueDate,
        decimal monthlyRate,
        DateOnly today,
        DateTimeOffset createdAt)
    {
        var errors = Validate(sellerId, receivableId, faceValue, dueDate, today);
        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }

        int daysToDue = dueDate.DayNumber - today.DayNumber;
        Money discount = DiscountCalculator.Calculate(faceValue, monthlyRate, daysToDue);

        // Validate above guarantees sellerId and receivableId are neither null nor whitespace.
        return new AnticipationRequest(
            sellerId!,
            receivableId!,
            faceValue,
            dueDate,
            AnticipationStatus.Pending,
            discount,
            createdAt);
    }

    // Only PENDING requests transition; finalized requests return false for SQS at-least-once idempotency (ADR-0013).
    public bool Process(DateOnly today)
    {
        if (Status != AnticipationStatus.Pending)
        {
            return false;
        }

        var errors = Validate(SellerId, ReceivableId, FaceValue, DueDate, today);
        Status = errors.Count == 0
            ? AnticipationStatus.Approved
            : AnticipationStatus.Rejected;

        return true;
    }

    // Rebuilds a stored item without re-validating or recalculating the discount (ADR-0014).
    public static AnticipationRequest Restore(
        string sellerId,
        string receivableId,
        Money faceValue,
        DateOnly dueDate,
        AnticipationStatus status,
        Money discount,
        DateTimeOffset createdAt)
    {
        return new AnticipationRequest(
            sellerId,
            receivableId,
            faceValue,
            dueDate,
            status,
            discount,
            createdAt);
    }
}
