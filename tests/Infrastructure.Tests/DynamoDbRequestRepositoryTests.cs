using System.Globalization;
using Amazon.DynamoDBv2.Model;
using Domain;
using FluentAssertions;
using Infrastructure;

namespace Infrastructure.Tests;

[TestFixture]
public class DynamoDbRequestRepositoryTests
{
    private const string SellerIdAttribute = "sellerId";
    private const string ReceivableIdAttribute = "receivableId";
    private const string FaceValueAttribute = "faceValue";
    private const string DueDateAttribute = "dueDate";
    private const string StatusAttribute = "status";
    private const string DiscountAttribute = "discount";
    private const string CreatedAtAttribute = "createdAt";
    private const string PendingStatusText = "PENDING";
    private const string DueDateFormat = "yyyy-MM-dd";

    private const decimal DefaultMonthlyRate = 0.02m;
    private const int ParallelAddCount = 10;

    private static readonly DateOnly Today = new(2027, 1, 9);
    private static readonly DateOnly DefaultDueDate = new(2027, 3, 10);
    private static readonly DateTimeOffset FixedCreatedAt = new(2027, 1, 9, 12, 34, 56, 789, TimeSpan.Zero);

    private DynamoDbRequestRepository _repository = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new DynamoDbRequestRepository(
            DynamoDbTestFixture.Client,
            new DynamoDbOptions { TableName = DynamoDbTestFixture.TableName });
    }

    [Test]
    public async Task TryAddAsync_WithNewRequest_ReturnsTrueAndGetAsyncReturnsEqualFields()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-1";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        bool added = await _repository.TryAddAsync(request);
        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        added.Should().BeTrue();
        loaded.Should().NotBeNull();
        loaded!.SellerId.Should().Be(request.SellerId);
        loaded.ReceivableId.Should().Be(request.ReceivableId);
        loaded.FaceValue.Should().Be(request.FaceValue);
        loaded.DueDate.Should().Be(request.DueDate);
        loaded.Discount.Should().Be(request.Discount);
        loaded.Status.Should().Be(AnticipationStatus.Pending);
        loaded.CreatedAt.Should().Be(request.CreatedAt);
    }

    [Test]
    public async Task TryAddAsync_WhenSamePairAddedTwiceWithDifferentFaceValue_ReturnsFalseAndKeepsOriginalItem()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-dup";
        var original = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);
        var duplicate = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(2500m),
            DefaultDueDate.AddDays(10),
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt.AddMinutes(5));

        bool firstAdded = await _repository.TryAddAsync(original);
        bool secondAdded = await _repository.TryAddAsync(duplicate);
        AnticipationRequest? stored = await _repository.GetAsync(sellerId, receivableId);

        firstAdded.Should().BeTrue();
        secondAdded.Should().BeFalse();
        stored.Should().NotBeNull();
        stored!.FaceValue.Should().Be(original.FaceValue);
        stored.Discount.Should().Be(original.Discount);
        stored.DueDate.Should().Be(original.DueDate);
        stored.CreatedAt.Should().Be(original.CreatedAt);
    }

    [Test]
    public async Task TryAddAsync_WhenCalledTenTimesInParallelForSamePair_OnlyOneReturnsTrue()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-parallel";

        Task<bool>[] tasks = Enumerable.Range(0, ParallelAddCount)
            .Select(index =>
            {
                var request = AnticipationRequest.Create(
                    sellerId,
                    receivableId,
                    new Money(1000m + index),
                    DefaultDueDate,
                    DefaultMonthlyRate,
                    Today,
                    FixedCreatedAt);

                return _repository.TryAddAsync(request);
            })
            .ToArray();

        bool[] results = await Task.WhenAll(tasks);

        results.Count(result => result).Should().Be(1);
        results.Count(result => !result).Should().Be(ParallelAddCount - 1);
    }

    [Test]
    public async Task GetAsync_ForUnknownPair_ReturnsNull()
    {
        AnticipationRequest? loaded = await _repository.GetAsync(NewSellerId(), "missing-rec");

        loaded.Should().BeNull();
    }

    [TestCase("1234567.89", "0.07")]
    public async Task TryAddAsync_AndGetAsync_RoundTripsExactDecimals(
        string faceValueText,
        string discountText)
    {
        decimal faceValue = decimal.Parse(faceValueText, CultureInfo.InvariantCulture);
        decimal discount = decimal.Parse(discountText, CultureInfo.InvariantCulture);
        string sellerId = NewSellerId();
        string receivableId = "rec-money";
        var request = AnticipationRequest.Restore(
            sellerId,
            receivableId,
            new Money(faceValue),
            DefaultDueDate,
            AnticipationStatus.Pending,
            new Money(discount),
            FixedCreatedAt);

        await _repository.TryAddAsync(request);
        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        loaded.Should().NotBeNull();
        loaded!.FaceValue.Amount.Should().Be(faceValue);
        loaded.Discount.Amount.Should().Be(discount);
    }

    [Test]
    public async Task TryAddAsync_WritesExplicitPendingStatusAndIsoDateInRawItem()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-raw";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        await _repository.TryAddAsync(request);

        GetItemResponse raw = await DynamoDbTestFixture.Client.GetItemAsync(new GetItemRequest
        {
            TableName = DynamoDbTestFixture.TableName,
            Key = new Dictionary<string, AttributeValue>
            {
                [SellerIdAttribute] = new AttributeValue { S = sellerId },
                [ReceivableIdAttribute] = new AttributeValue { S = receivableId }
            },
            ConsistentRead = true
        });

        raw.Item[StatusAttribute].S.Should().Be(PendingStatusText);
        raw.Item[DueDateAttribute].S.Should().Be(DefaultDueDate.ToString(DueDateFormat, CultureInfo.InvariantCulture));
    }

    [Test]
    public async Task TryUpdateStatusAsync_FromPendingToApproved_ReturnsTrueAndLeavesOtherFieldsUnchanged()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-approve";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        await _repository.TryAddAsync(request);
        bool updated = await _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Approved);
        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        updated.Should().BeTrue();
        loaded.Should().NotBeNull();
        loaded!.Status.Should().Be(AnticipationStatus.Approved);
        loaded.FaceValue.Should().Be(request.FaceValue);
        loaded.DueDate.Should().Be(request.DueDate);
        loaded.Discount.Should().Be(request.Discount);
        loaded.CreatedAt.Should().Be(request.CreatedAt);
    }

    [Test]
    public async Task TryUpdateStatusAsync_WhenSameUpdateRepeated_ReturnsFalseAndStatusRemainsApproved()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-repeat-update";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        await _repository.TryAddAsync(request);
        bool firstUpdate = await _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Approved);
        bool secondUpdate = await _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Approved);
        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        firstUpdate.Should().BeTrue();
        secondUpdate.Should().BeFalse();
        loaded!.Status.Should().Be(AnticipationStatus.Approved);
    }

    [Test]
    public async Task TryUpdateStatusAsync_WhenAlreadyApprovedAndUpdatingToRejected_ReturnsFalseAndStaysApproved()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-approved-then-rejected";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        await _repository.TryAddAsync(request);
        await _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Approved);

        bool rejectedUpdate = await _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Rejected);
        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        rejectedUpdate.Should().BeFalse();
        loaded!.Status.Should().Be(AnticipationStatus.Approved);
    }

    [Test]
    public async Task TryUpdateStatusAsync_WhenApprovedAndRejectedRunInParallel_ExactlyOneReturnsTrue()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-parallel-update";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        await _repository.TryAddAsync(request);

        Task<bool> approveTask = _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Approved);
        Task<bool> rejectTask = _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Rejected);
        bool[] results = await Task.WhenAll(approveTask, rejectTask);

        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        results.Count(result => result).Should().Be(1);
        loaded.Should().NotBeNull();
        loaded!.Status.Should().Be(results[0] ? AnticipationStatus.Approved : AnticipationStatus.Rejected);
    }

    [Test]
    public async Task TryUpdateStatusAsync_WhenRequestDoesNotExist_ReturnsFalseAndDoesNotCreateItem()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-missing-update";

        bool updated = await _repository.TryUpdateStatusAsync(sellerId, receivableId, AnticipationStatus.Approved);
        AnticipationRequest? loaded = await _repository.GetAsync(sellerId, receivableId);

        updated.Should().BeFalse();
        loaded.Should().BeNull();
    }

    [Test]
    public async Task GetAsync_WhenStoredStatusIsUnknown_Throws()
    {
        string sellerId = NewSellerId();
        string receivableId = "rec-unknown-status";

        await DynamoDbTestFixture.Client.PutItemAsync(new PutItemRequest
        {
            TableName = DynamoDbTestFixture.TableName,
            Item = new Dictionary<string, AttributeValue>
            {
                [SellerIdAttribute] = new AttributeValue { S = sellerId },
                [ReceivableIdAttribute] = new AttributeValue { S = receivableId },
                [FaceValueAttribute] = new AttributeValue { N = "1000.00" },
                [DueDateAttribute] = new AttributeValue { S = DefaultDueDate.ToString(DueDateFormat, CultureInfo.InvariantCulture) },
                [StatusAttribute] = new AttributeValue { S = "UNKNOWN" },
                [DiscountAttribute] = new AttributeValue { N = "40.00" },
                [CreatedAtAttribute] = new AttributeValue { S = FixedCreatedAt.ToString("O", CultureInfo.InvariantCulture) }
            }
        });

        Func<Task> act = () => _repository.GetAsync(sellerId, receivableId);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task RepositoryOperations_WhenTableDoesNotExist_PropagateException()
    {
        var missingTableRepository = new DynamoDbRequestRepository(
            DynamoDbTestFixture.Client,
            new DynamoDbOptions { TableName = $"MissingTable-{Guid.NewGuid():N}" });

        string sellerId = NewSellerId();
        string receivableId = "rec-missing-table";
        var request = AnticipationRequest.Create(
            sellerId,
            receivableId,
            new Money(1000m),
            DefaultDueDate,
            DefaultMonthlyRate,
            Today,
            FixedCreatedAt);

        Func<Task> tryAddAct = () => missingTableRepository.TryAddAsync(request);
        Func<Task> getAct = () => missingTableRepository.GetAsync(sellerId, receivableId);
        Func<Task> tryUpdateAct = () => missingTableRepository.TryUpdateStatusAsync(
            sellerId,
            receivableId,
            AnticipationStatus.Approved);

        await tryAddAct.Should().ThrowAsync<ResourceNotFoundException>();
        await getAct.Should().ThrowAsync<ResourceNotFoundException>();
        await tryUpdateAct.Should().ThrowAsync<ResourceNotFoundException>();
    }

    private static string NewSellerId() => $"seller-{Guid.NewGuid():N}";
}
