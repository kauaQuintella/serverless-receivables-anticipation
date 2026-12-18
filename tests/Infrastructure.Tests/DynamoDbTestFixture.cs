using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;

namespace Infrastructure.Tests;

[SetUpFixture]
public sealed class DynamoDbTestFixture
{
    private const string EndpointEnvVar = "DYNAMODB_ENDPOINT";
    private const string DefaultEndpoint = "http://localhost:8000";
    private const string LocalRegion = "us-east-1";
    private const string DummyAccessKey = "local";
    private const string DummySecretKey = "local";
    private const string SellerIdAttribute = "sellerId";
    private const string ReceivableIdAttribute = "receivableId";

    private bool _tableCreated;

    public static IAmazonDynamoDB Client { get; private set; } = null!;
    public static string TableName { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        string? configuredEndpoint = Environment.GetEnvironmentVariable(EndpointEnvVar);
        string endpoint = string.IsNullOrWhiteSpace(configuredEndpoint)
            ? DefaultEndpoint
            : configuredEndpoint;

        // AuthenticationRegion keeps AWS v4 signing on us-east-1 without clearing ServiceURL.
        var config = new AmazonDynamoDBConfig
        {
            ServiceURL = endpoint,
            AuthenticationRegion = LocalRegion
        };

        // Dummy credentials ensure tests never use real AWS credentials (ADR-0033).
        Client = new AmazonDynamoDBClient(new BasicAWSCredentials(DummyAccessKey, DummySecretKey), config);
        TableName = $"AnticipationRequests-test-{Guid.NewGuid():N}";

        await Client.CreateTableAsync(new CreateTableRequest
        {
            TableName = TableName,
            AttributeDefinitions =
            [
                new AttributeDefinition(SellerIdAttribute, ScalarAttributeType.S),
                new AttributeDefinition(ReceivableIdAttribute, ScalarAttributeType.S)
            ],
            KeySchema =
            [
                new KeySchemaElement(SellerIdAttribute, KeyType.HASH),
                new KeySchemaElement(ReceivableIdAttribute, KeyType.RANGE)
            ],
            BillingMode = BillingMode.PAY_PER_REQUEST
        });

        _tableCreated = true;
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_tableCreated)
        {
            await Client.DeleteTableAsync(TableName);
        }

        Client?.Dispose();
    }
}
