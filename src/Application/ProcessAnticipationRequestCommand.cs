namespace Application;

public sealed record ProcessAnticipationRequestCommand(
    string SellerId,
    string ReceivableId);
