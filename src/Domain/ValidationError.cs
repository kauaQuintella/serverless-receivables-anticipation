namespace Domain;

public enum ValidationError
{
    SellerIdRequired,
    ReceivableIdRequired,
    FaceValueNotPositive,
    DueDateInThePast,
    TermTooLong
}
