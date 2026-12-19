namespace Functions;

public sealed record CreateAnticipationHttpRequest(
    string? SellerId,
    string? ReceivableId,
    decimal FaceValue,
    DateOnly DueDate);

public sealed record AnticipationRequestResponse(
    string SellerId,
    string ReceivableId,
    decimal FaceValue,
    string DueDate,
    string Status,
    decimal Discount,
    string CreatedAt);

public sealed record ErrorItemResponse(string Code, string Message);

public sealed record ErrorResponse(IReadOnlyList<ErrorItemResponse> Errors);
