using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Application;
using Domain;

namespace Infrastructure;

public sealed class DynamoDbRequestRepository : IRequestRepository
{
    private const string StatusNamePlaceholder = "#status";
    private const string NewStatusValuePlaceholder = ":newStatus";
    private const string PendingStatusValuePlaceholder = ":pending";

    private readonly IAmazonDynamoDB _client;
    private readonly string _tableName;

    public DynamoDbRequestRepository(IAmazonDynamoDB client, DynamoDbOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(client);

        _client = client;
        _tableName = string.IsNullOrWhiteSpace(options?.TableName)
            ? DynamoDbOptions.DefaultTableName
            : options.TableName;
    }

    public async Task<bool> TryAddAsync(AnticipationRequest request, CancellationToken cancellationToken = default)
    {
        var putRequest = new PutItemRequest
        {
            TableName = _tableName,
            Item = DynamoDbRequestMapper.ToItem(request),
            // Fails atomically if an item with the same (sellerId, receivableId) key already exists (ADR-0002, ADR-0017).
            ConditionExpression = $"attribute_not_exists({DynamoDbRequestMapper.SellerIdAttribute})"
        };

        try
        {
            await _client.PutItemAsync(putRequest, cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    public async Task<AnticipationRequest?> GetAsync(
        string sellerId,
        string receivableId,
        CancellationToken cancellationToken = default)
    {
        var getRequest = new GetItemRequest
        {
            TableName = _tableName,
            Key = DynamoDbRequestMapper.ToKey(sellerId, receivableId),
            // Consistent read ensures duplicate fallback sees the item immediately after a failed TryAddAsync.
            ConsistentRead = true
        };

        GetItemResponse response = await _client.GetItemAsync(getRequest, cancellationToken);

        if (response.Item is null || response.Item.Count == 0)
        {
            return null;
        }

        return DynamoDbRequestMapper.FromItem(response.Item);
    }

    public async Task<bool> TryUpdateStatusAsync(
        string sellerId,
        string receivableId,
        AnticipationStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var updateRequest = new UpdateItemRequest
        {
            TableName = _tableName,
            Key = DynamoDbRequestMapper.ToKey(sellerId, receivableId),
            UpdateExpression = $"SET {StatusNamePlaceholder} = {NewStatusValuePlaceholder}",
            // Only PENDING items may transition; prevents creating a missing item or overwriting a finalized status (ADR-0025).
            ConditionExpression = $"{StatusNamePlaceholder} = {PendingStatusValuePlaceholder}",
            ExpressionAttributeNames = new Dictionary<string, string>
            {
                // "status" is a DynamoDB reserved keyword, so expressions reference it through #status.
                [StatusNamePlaceholder] = DynamoDbRequestMapper.StatusAttribute
            },
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [NewStatusValuePlaceholder] = new AttributeValue { S = DynamoDbRequestMapper.ToStatusString(newStatus) },
                [PendingStatusValuePlaceholder] = new AttributeValue { S = DynamoDbRequestMapper.PendingStatusText }
            }
        };

        try
        {
            await _client.UpdateItemAsync(updateRequest, cancellationToken);
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }
}
