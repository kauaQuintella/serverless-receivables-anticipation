using System.Globalization;
using System.Text;
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.Lambda.Serialization.SystemTextJson;
using Application;
using Domain;

// Tells the AWS Lambda runtime how to convert the outer API Gateway event JSON (ADR-0041).
[assembly: LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]

namespace Functions;

public sealed class CreateAnticipationRequestHandler
{
    private const string DueDateFormat = "yyyy-MM-dd";
    private const string CreatedAtFormat = "O";
    private const string InvalidRequestBodyCode = "InvalidRequestBody";
    private const string InvalidRequestBodyMessage =
        "Request body must be valid JSON with numeric faceValue and dueDate in yyyy-MM-dd format.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly CreateAnticipationRequestService _service;

    // Plain constructor injection; real AWS wiring comes in cards #12/#13 (ADR-0038).
    public CreateAnticipationRequestHandler(CreateAnticipationRequestService service)
    {
        _service = service;
    }

    public async Task<APIGatewayHttpApiV2ProxyResponse> HandleAsync(APIGatewayHttpApiV2ProxyRequest request)
    {
        if (!TryParseRequestBody(request, out CreateAnticipationHttpRequest? body))
        {
            return BuildErrorResponse([new ErrorItemResponse(InvalidRequestBodyCode, InvalidRequestBodyMessage)]);
        }

        var command = new CreateAnticipationRequestCommand(
            body!.SellerId,
            body.ReceivableId,
            body.FaceValue,
            body.DueDate);

        // Unexpected exceptions are intentionally not caught so Lambda surfaces failures (ADR-0039).
        CreateAnticipationRequestResult result = await _service.HandleAsync(command, CancellationToken.None);

        return result.Outcome switch
        {
            CreateAnticipationOutcome.Created => BuildSuccessResponse(201, result.Request!),
            CreateAnticipationOutcome.AlreadyExists => BuildSuccessResponse(200, result.Request!),
            CreateAnticipationOutcome.Invalid => BuildErrorResponse(
                result.Errors
                    .Select(e => new ErrorItemResponse(e.ToString(), ValidationErrorMapper.GetMessage(e)))
                    .ToArray()),
            _ => throw new InvalidOperationException($"Unsupported outcome '{result.Outcome}'.")
        };
    }

    // Strict camelCase JsonDocument parsing avoids float/double coercion and keeps every rule explicit (ADR-0043).
    private static bool TryParseRequestBody(
        APIGatewayHttpApiV2ProxyRequest request,
        out CreateAnticipationHttpRequest? parsed)
    {
        parsed = null;

        if (!TryDecodeBodyText(request, out string? rawBody) || string.IsNullOrWhiteSpace(rawBody))
        {
            return false;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(rawBody);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!TryReadOptionalString(root, "sellerId", out string? sellerId) ||
                !TryReadOptionalString(root, "receivableId", out string? receivableId))
            {
                return false;
            }

            if (!root.TryGetProperty("faceValue", out JsonElement faceValueElement) ||
                faceValueElement.ValueKind != JsonValueKind.Number ||
                !faceValueElement.TryGetDecimal(out decimal faceValue))
            {
                return false;
            }

            if (!root.TryGetProperty("dueDate", out JsonElement dueDateElement) ||
                dueDateElement.ValueKind != JsonValueKind.String ||
                !DateOnly.TryParseExact(
                    dueDateElement.GetString(),
                    DueDateFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly dueDate))
            {
                return false;
            }

            parsed = new CreateAnticipationHttpRequest(sellerId, receivableId, faceValue, dueDate);
            return true;
        }
    }

    private static bool TryDecodeBodyText(APIGatewayHttpApiV2ProxyRequest request, out string? bodyText)
    {
        bodyText = null;
        if (string.IsNullOrWhiteSpace(request.Body))
        {
            return false;
        }

        if (!request.IsBase64Encoded)
        {
            bodyText = request.Body;
            return true;
        }

        byte[] buffer = new byte[request.Body.Length];
        if (!Convert.TryFromBase64String(request.Body, buffer, out int bytesWritten))
        {
            return false;
        }

        bodyText = Encoding.UTF8.GetString(buffer, 0, bytesWritten);
        return true;
    }

    // Missing or null IDs pass through as null so Domain rule BR-5 reports them instead of InvalidRequestBody.
    private static bool TryReadOptionalString(JsonElement root, string propertyName, out string? value)
    {
        value = null;
        if (!root.TryGetProperty(propertyName, out JsonElement element) ||
            element.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString();
        return true;
    }

    private static APIGatewayHttpApiV2ProxyResponse BuildSuccessResponse(int statusCode, AnticipationRequest request)
    {
        var dto = new AnticipationRequestResponse(
            request.SellerId,
            request.ReceivableId,
            request.FaceValue.Amount,
            request.DueDate.ToString(DueDateFormat, CultureInfo.InvariantCulture),
            ToStatusString(request.Status),
            request.Discount.Amount,
            request.CreatedAt.ToString(CreatedAtFormat, CultureInfo.InvariantCulture));

        return BuildJsonResponse(statusCode, dto);
    }

    private static APIGatewayHttpApiV2ProxyResponse BuildErrorResponse(IReadOnlyList<ErrorItemResponse> errors) =>
        BuildJsonResponse(400, new ErrorResponse(errors));

    private static APIGatewayHttpApiV2ProxyResponse BuildJsonResponse<T>(int statusCode, T payload) =>
        new()
        {
            StatusCode = statusCode,
            Headers = new Dictionary<string, string>
            {
                ["Content-Type"] = "application/json"
            },
            Body = JsonSerializer.Serialize(payload, JsonOptions)
        };

    // Match the exact status words stored in DynamoDB (ADR-0032).
    private static string ToStatusString(AnticipationStatus status) =>
        status switch
        {
            AnticipationStatus.Pending => "PENDING",
            AnticipationStatus.Approved => "APPROVED",
            AnticipationStatus.Rejected => "REJECTED",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported anticipation status.")
        };
}
