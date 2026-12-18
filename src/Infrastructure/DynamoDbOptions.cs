namespace Infrastructure;

public sealed class DynamoDbOptions
{
    public const string DefaultTableName = "AnticipationRequests";

    public string TableName { get; init; } = DefaultTableName;
}
