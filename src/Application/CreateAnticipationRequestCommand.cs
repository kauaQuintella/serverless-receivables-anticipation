namespace Application;

public sealed record CreateAnticipationRequestCommand(
    string? SellerId,
    string? ReceivableId,
    decimal FaceValue,
    DateOnly DueDate);
