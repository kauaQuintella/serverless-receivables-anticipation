using Domain;

namespace Functions;

public static class ValidationErrorMapper
{
    // Single place for HTTP 400 error text so Domain stays free of presentation wording (ADR-0016, ADR-0018).
    public static string GetMessage(ValidationError error) =>
        error switch
        {
            ValidationError.SellerIdRequired => "sellerId is required and cannot be blank.",
            ValidationError.ReceivableIdRequired => "receivableId is required and cannot be blank.",
            ValidationError.FaceValueNotPositive => "faceValue must be greater than zero.",
            ValidationError.DueDateInThePast => "dueDate cannot be in the past.",
            ValidationError.TermTooLong => "dueDate cannot be more than 180 days from today.",
            _ => throw new ArgumentOutOfRangeException(nameof(error), error, "Unsupported validation error.")
        };
}
