using System.Globalization;
using System.Text;
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Application;
using Domain;
using FluentAssertions;
using Functions;
using NSubstitute;

namespace Functions.Tests;

[TestFixture]
public class CreateAnticipationRequestHandlerTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(FixedUtcNow.UtcDateTime);

    private IRequestRepository _repository = null!;
    private IRequestPublisher _publisher = null!;
    private IClock _clock = null!;
    private AnticipationOptions _options = null!;
    private CreateAnticipationRequestService _service = null!;
    private CreateAnticipationRequestHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IRequestRepository>();
        _publisher = Substitute.For<IRequestPublisher>();
        _clock = Substitute.For<IClock>();
        _clock.UtcNow.Returns(FixedUtcNow);
        _options = new AnticipationOptions { MonthlyRate = 0.02m };
        _service = new CreateAnticipationRequestService(_repository, _publisher, _clock, _options);
        _handler = new CreateAnticipationRequestHandler(_service);
    }

    [Test]
    public async Task HandleAsync_WithValidBody_Returns201WithCreatedRequest()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        DateOnly dueDate = Today.AddDays(60);
        string body = BuildValidJson("seller-1", "rec-1", "1000", dueDate);

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(201);
        response.Headers.Should().ContainKey("Content-Type")
            .WhoseValue.Should().Be("application/json");

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement root = doc.RootElement;
        root.GetProperty("sellerId").GetString().Should().Be("seller-1");
        root.GetProperty("receivableId").GetString().Should().Be("rec-1");
        root.GetProperty("faceValue").GetDecimal().Should().Be(1000m);
        root.GetProperty("dueDate").GetString().Should().Be(dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        root.GetProperty("status").GetString().Should().Be("PENDING");
        root.GetProperty("discount").GetDecimal().Should().Be(40.00m);
        root.GetProperty("createdAt").GetString().Should().Be(FixedUtcNow.ToString("O", CultureInfo.InvariantCulture));
    }

    [Test]
    public async Task HandleAsync_WithValidBody_UsesApplicationJsonHeaderAndCamelCaseFields()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        DateOnly dueDate = Today.AddDays(60);
        string body = BuildValidJson("seller-1", "rec-1", "1000", dueDate);

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(201);
        response.Headers["Content-Type"].Should().Be("application/json");

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        string[] propertyNames = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        propertyNames.Should().BeEquivalentTo(
            ["sellerId", "receivableId", "faceValue", "dueDate", "status", "discount", "createdAt"]);
        doc.RootElement.GetProperty("dueDate").GetString()
            .Should().MatchRegex(@"^\d{4}-\d{2}-\d{2}$");
    }

    [Test]
    public async Task HandleAsync_WhenRequestAlreadyExists_Returns200WithStoredRequest()
    {
        DateOnly storedDueDate = Today.AddDays(30);
        DateTimeOffset storedCreatedAt = FixedUtcNow.AddMinutes(-10);
        var storedRequest = AnticipationRequest.Restore(
            "seller-1",
            "rec-1",
            new Money(500m),
            storedDueDate,
            AnticipationStatus.Approved,
            new Money(10.00m),
            storedCreatedAt);

        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _repository.GetAsync("seller-1", "rec-1", Arg.Any<CancellationToken>())
            .Returns(storedRequest);

        string body = BuildValidJson("seller-1", "rec-1", "1000", Today.AddDays(60));

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(200);
        response.Headers["Content-Type"].Should().Be("application/json");

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement root = doc.RootElement;
        root.GetProperty("sellerId").GetString().Should().Be("seller-1");
        root.GetProperty("receivableId").GetString().Should().Be("rec-1");
        root.GetProperty("faceValue").GetDecimal().Should().Be(500m);
        root.GetProperty("dueDate").GetString().Should().Be(storedDueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        root.GetProperty("status").GetString().Should().Be("APPROVED");
        root.GetProperty("discount").GetDecimal().Should().Be(10.00m);
        root.GetProperty("createdAt").GetString().Should().Be(storedCreatedAt.ToString("O", CultureInfo.InvariantCulture));

        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    [TestCase("seller-1", "rec-1", "0", 30, "FaceValueNotPositive")]
    [TestCase("seller-1", "rec-1", "1000", -1, "DueDateInThePast")]
    [TestCase("seller-1", "rec-1", "1000", 181, "TermTooLong")]
    [TestCase("   ", "rec-1", "1000", 30, "SellerIdRequired")]
    [TestCase("seller-1", "   ", "1000", 30, "ReceivableIdRequired")]
    public async Task HandleAsync_WithDomainValidationError_Returns400WithMatchingCodeAndMessage(
        string sellerId,
        string receivableId,
        string faceValueJson,
        int daysOffset,
        string expectedCode)
    {
        decimal parsedFaceValue = decimal.Parse(faceValueJson, CultureInfo.InvariantCulture);
        string body = BuildValidJson(
            sellerId,
            receivableId,
            parsedFaceValue.ToString(CultureInfo.InvariantCulture),
            Today.AddDays(daysOffset));

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(400);
        response.Headers["Content-Type"].Should().Be("application/json");

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement errors = doc.RootElement.GetProperty("errors");
        errors.GetArrayLength().Should().Be(1);
        errors[0].GetProperty("code").GetString().Should().Be(expectedCode);
        errors[0].GetProperty("message").GetString().Should().NotBeNullOrWhiteSpace();

        await _repository.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_WithMultipleDomainErrors_ReturnsAllErrorsInOrder()
    {
        string body = BuildValidJson("", "   ", "0", Today.AddDays(-1));

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(400);

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement errors = doc.RootElement.GetProperty("errors");
        string?[] codes = errors.EnumerateArray().Select(e => e.GetProperty("code").GetString()).ToArray();
        codes.Should().Equal(
            "SellerIdRequired",
            "ReceivableIdRequired",
            "FaceValueNotPositive",
            "DueDateInThePast");

        foreach (JsonElement error in errors.EnumerateArray())
        {
            error.GetProperty("message").GetString().Should().NotBeNullOrWhiteSpace();
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("{not valid json")]
    [TestCase("""{"sellerId":"seller-1","receivableId":"rec-1","dueDate":"2027-02-15"}""")]
    [TestCase("""{"sellerId":"seller-1","receivableId":"rec-1","faceValue":1000}""")]
    [TestCase("""{"sellerId":"seller-1","receivableId":"rec-1","faceValue":1000,"dueDate":"not-a-date"}""")]
    [TestCase("""{"sellerId":"seller-1","receivableId":"rec-1","faceValue":"abc","dueDate":"2027-02-15"}""")]
    public async Task HandleAsync_WithInvalidRequestBody_Returns400AndDoesNotCallServiceDependencies(string? body)
    {
        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(400);
        response.Headers["Content-Type"].Should().Be("application/json");

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement errors = doc.RootElement.GetProperty("errors");
        errors.GetArrayLength().Should().Be(1);
        errors[0].GetProperty("code").GetString().Should().Be("InvalidRequestBody");
        errors[0].GetProperty("message").GetString().Should().NotBeNullOrWhiteSpace();

        _ = _clock.DidNotReceive().UtcNow;
        await _repository.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs().GetAsync(default!, default!, default);
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_WithBase64EncodedValidBody_ReturnsSame201ResponseAsPlainBody()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        DateOnly dueDate = Today.AddDays(60);
        string plainBody = BuildValidJson("seller-1", "rec-1", "1000", dueDate);
        string encodedBody = Convert.ToBase64String(Encoding.UTF8.GetBytes(plainBody));

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(
            CreateRequest(encodedBody, isBase64Encoded: true));

        response.StatusCode.Should().Be(201);
        response.Headers["Content-Type"].Should().Be("application/json");

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement root = doc.RootElement;
        root.GetProperty("sellerId").GetString().Should().Be("seller-1");
        root.GetProperty("receivableId").GetString().Should().Be("rec-1");
        root.GetProperty("faceValue").GetDecimal().Should().Be(1000m);
        root.GetProperty("dueDate").GetString().Should().Be(dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        root.GetProperty("status").GetString().Should().Be("PENDING");
        root.GetProperty("discount").GetDecimal().Should().Be(40.00m);
        root.GetProperty("createdAt").GetString().Should().Be(FixedUtcNow.ToString("O", CultureInfo.InvariantCulture));
    }

    [Test]
    public async Task HandleAsync_WhenSellerIdIsMissingFromJson_ReturnsSellerIdRequiredNotInvalidRequestBody()
    {
        string body = $$"""{"receivableId":"rec-1","faceValue":1000,"dueDate":"{{Today.AddDays(60):yyyy-MM-dd}}"}""";

        APIGatewayHttpApiV2ProxyResponse response = await _handler.HandleAsync(CreateRequest(body));

        response.StatusCode.Should().Be(400);

        using JsonDocument doc = JsonDocument.Parse(response.Body);
        JsonElement errors = doc.RootElement.GetProperty("errors");
        errors.GetArrayLength().Should().Be(1);
        errors[0].GetProperty("code").GetString().Should().Be("SellerIdRequired");
        errors[0].GetProperty("message").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void ValidationErrorMapper_CoversEveryEnumValueWithNonEmptyMessage()
    {
        foreach (ValidationError error in Enum.GetValues<ValidationError>())
        {
            string message = ValidationErrorMapper.GetMessage(error);
            message.Should().NotBeNullOrWhiteSpace($"ValidationError.{error} must have an HTTP message.");
        }
    }

    [Test]
    public async Task HandleAsync_WhenRepositoryThrows_PropagatesException()
    {
        var expectedException = new InvalidOperationException("Database unavailable");
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<bool>(expectedException));
        string body = BuildValidJson("seller-1", "rec-1", "1000", Today.AddDays(60));

        Func<Task> act = () => _handler.HandleAsync(CreateRequest(body));

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();
        thrown.Which.Should().BeSameAs(expectedException);
    }

    [Test]
    public async Task HandleAsync_WhenPublisherThrows_PropagatesException()
    {
        var expectedException = new InvalidOperationException("Queue unavailable");
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _publisher.PublishAsync("seller-1", "rec-1", Arg.Any<CancellationToken>())
            .Returns(Task.FromException(expectedException));
        string body = BuildValidJson("seller-1", "rec-1", "1000", Today.AddDays(60));

        Func<Task> act = () => _handler.HandleAsync(CreateRequest(body));

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();
        thrown.Which.Should().BeSameAs(expectedException);
    }

    private static APIGatewayHttpApiV2ProxyRequest CreateRequest(string? body, bool isBase64Encoded = false) =>
        new()
        {
            Body = body,
            IsBase64Encoded = isBase64Encoded
        };

    private static string BuildValidJson(string sellerId, string receivableId, string faceValueNumber, DateOnly dueDate)
    {
        string escapedSeller = JsonSerializer.Serialize(sellerId);
        string escapedReceivable = JsonSerializer.Serialize(receivableId);
        string formattedDate = dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return $$"""{"sellerId":{{escapedSeller}},"receivableId":{{escapedReceivable}},"faceValue":{{faceValueNumber}},"dueDate":"{{formattedDate}}"}""";
    }
}
