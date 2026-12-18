using System.Globalization;
using Amazon.DynamoDBv2.Model;
using Domain;

namespace Infrastructure;

internal static class DynamoDbRequestMapper
{
    public const string SellerIdAttribute = "sellerId";
    public const string ReceivableIdAttribute = "receivableId";
    public const string FaceValueAttribute = "faceValue";
    public const string DueDateAttribute = "dueDate";
    public const string StatusAttribute = "status";
    public const string DiscountAttribute = "discount";
    public const string CreatedAtAttribute = "createdAt";

    public const string PendingStatusText = "PENDING";
    public const string ApprovedStatusText = "APPROVED";
    public const string RejectedStatusText = "REJECTED";

    private const string DueDateFormat = "yyyy-MM-dd";
    private const string CreatedAtFormat = "O";

    public static Dictionary<string, AttributeValue> ToKey(string sellerId, string receivableId) =>
        new()
        {
            [SellerIdAttribute] = new AttributeValue { S = sellerId },
            [ReceivableIdAttribute] = new AttributeValue { S = receivableId }
        };

    public static Dictionary<string, AttributeValue> ToItem(AnticipationRequest request) =>
        new()
        {
            [SellerIdAttribute] = new AttributeValue { S = request.SellerId },
            [ReceivableIdAttribute] = new AttributeValue { S = request.ReceivableId },
            // Store numbers as invariant-culture strings inside DynamoDB N attributes so decimals stay exact (ADR-0032).
            [FaceValueAttribute] = new AttributeValue { N = request.FaceValue.Amount.ToString(CultureInfo.InvariantCulture) },
            [DueDateAttribute] = new AttributeValue { S = request.DueDate.ToString(DueDateFormat, CultureInfo.InvariantCulture) },
            [StatusAttribute] = new AttributeValue { S = ToStatusString(request.Status) },
            [DiscountAttribute] = new AttributeValue { N = request.Discount.Amount.ToString(CultureInfo.InvariantCulture) },
            [CreatedAtAttribute] = new AttributeValue { S = request.CreatedAt.ToString(CreatedAtFormat, CultureInfo.InvariantCulture) }
        };

    public static AnticipationRequest FromItem(Dictionary<string, AttributeValue> item)
    {
        string sellerId = item[SellerIdAttribute].S;
        string receivableId = item[ReceivableIdAttribute].S;
        var faceValue = new Money(decimal.Parse(item[FaceValueAttribute].N, CultureInfo.InvariantCulture));
        DateOnly dueDate = DateOnly.ParseExact(item[DueDateAttribute].S, DueDateFormat, CultureInfo.InvariantCulture);
        AnticipationStatus status = ParseStatus(item[StatusAttribute].S);
        var discount = new Money(decimal.Parse(item[DiscountAttribute].N, CultureInfo.InvariantCulture));
        DateTimeOffset createdAt = DateTimeOffset.Parse(
            item[CreatedAtAttribute].S,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

        // Rebuild via Restore so stored requests with past due dates load without re-validation (ADR-0014).
        return AnticipationRequest.Restore(
            sellerId,
            receivableId,
            faceValue,
            dueDate,
            status,
            discount,
            createdAt);
    }

    // Map statuses explicitly instead of Enum.ToString/Parse so persisted values stay decoupled from C# names (ADR-0032).
    public static string ToStatusString(AnticipationStatus status) =>
        status switch
        {
            AnticipationStatus.Pending => PendingStatusText,
            AnticipationStatus.Approved => ApprovedStatusText,
            AnticipationStatus.Rejected => RejectedStatusText,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported anticipation status.")
        };

    private static AnticipationStatus ParseStatus(string status) =>
        status switch
        {
            PendingStatusText => AnticipationStatus.Pending,
            ApprovedStatusText => AnticipationStatus.Approved,
            RejectedStatusText => AnticipationStatus.Rejected,
            _ => throw new InvalidOperationException($"Unknown anticipation status '{status}'.")
        };
}
