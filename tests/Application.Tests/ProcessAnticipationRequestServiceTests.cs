using System.Globalization;
using Application;
using Domain;
using FluentAssertions;
using NSubstitute;

namespace Application.Tests;

[TestFixture]
public class ProcessAnticipationRequestServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(FixedUtcNow.UtcDateTime);

    private InMemoryRequestRepository _repository = null!;
    private IClock _clock = null!;
    private ProcessAnticipationRequestService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryRequestRepository();
        _clock = Substitute.For<IClock>();
        _clock.UtcNow.Returns(FixedUtcNow);
        _service = new ProcessAnticipationRequestService(_repository, _clock);
    }

    [Test]
    public async Task HandleAsync_WhenPendingRequestIsDueIn60Days_ReturnsApprovedAndStoresApprovedStatus()
    {
        var pending = CreateStoredRequest(
            dueDate: Today.AddDays(60),
            status: AnticipationStatus.Pending,
            discount: 40.00m);
        _repository.Seed(pending);

        var result = await _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        result.Outcome.Should().Be(ProcessAnticipationOutcome.Approved);
        var stored = _repository.FindStored("seller-1", "rec-1");
        stored.Should().NotBeNull();
        stored!.Status.Should().Be(AnticipationStatus.Approved);
    }

    [Test]
    public async Task HandleAsync_WhenPendingRequestDueDateIsYesterday_ReturnsRejectedAndStoresRejectedStatus()
    {
        var pending = CreateStoredRequest(
            dueDate: Today.AddDays(-1),
            status: AnticipationStatus.Pending,
            discount: 10.00m);
        _repository.Seed(pending);

        var result = await _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        result.Outcome.Should().Be(ProcessAnticipationOutcome.Rejected);
        var stored = _repository.FindStored("seller-1", "rec-1");
        stored.Should().NotBeNull();
        stored!.Status.Should().Be(AnticipationStatus.Rejected);
    }

    [Test]
    public async Task HandleAsync_WhenDateRollsOverPastDueDateAfterMidnightUtc_ReturnsRejected()
    {
        var pending = CreateStoredRequest(
            dueDate: new DateOnly(2026, 12, 17),
            status: AnticipationStatus.Pending,
            discount: 0.00m);
        _repository.Seed(pending);
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 12, 18, 0, 0, 1, TimeSpan.Zero));

        var result = await _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        result.Outcome.Should().Be(ProcessAnticipationOutcome.Rejected);
        var stored = _repository.FindStored("seller-1", "rec-1");
        stored.Should().NotBeNull();
        stored!.Status.Should().Be(AnticipationStatus.Rejected);
    }

    [Test]
    public async Task HandleAsync_WhenSameMessageIsProcessedTwice_FirstIsApprovedSecondIsAlreadyProcessedAndFinalStateMatchesOnce()
    {
        var pending = CreateStoredRequest(
            dueDate: Today.AddDays(60),
            status: AnticipationStatus.Pending,
            discount: 40.00m);
        _repository.Seed(pending);
        var command = new ProcessAnticipationRequestCommand("seller-1", "rec-1");

        var firstResult = await _service.HandleAsync(command);
        var stateAfterFirst = _repository.FindStored("seller-1", "rec-1");

        var secondResult = await _service.HandleAsync(command);
        var stateAfterSecond = _repository.FindStored("seller-1", "rec-1");

        firstResult.Outcome.Should().Be(ProcessAnticipationOutcome.Approved);
        secondResult.Outcome.Should().Be(ProcessAnticipationOutcome.AlreadyProcessed);
        _repository.TryUpdateCallCount.Should().Be(1);
        stateAfterSecond.Should().BeEquivalentTo(stateAfterFirst);
    }

    [TestCase(AnticipationStatus.Approved)]
    [TestCase(AnticipationStatus.Rejected)]
    public async Task HandleAsync_WhenRequestIsAlreadyFinalized_ReturnsAlreadyProcessedWithoutUpdating(
        AnticipationStatus initialStatus)
    {
        var finalized = CreateStoredRequest(
            dueDate: Today.AddDays(60),
            status: initialStatus,
            discount: 40.00m);
        _repository.Seed(finalized);

        var result = await _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        result.Outcome.Should().Be(ProcessAnticipationOutcome.AlreadyProcessed);
        _repository.TryUpdateCallCount.Should().Be(0);
        var stored = _repository.FindStored("seller-1", "rec-1");
        stored!.Status.Should().Be(initialStatus);
    }

    [Test]
    public async Task HandleAsync_WhenTryUpdateReturnsFalseBecauseOfLostRace_ReturnsAlreadyProcessedWithoutThrowing()
    {
        var pending = CreateStoredRequest(
            dueDate: Today.AddDays(60),
            status: AnticipationStatus.Pending,
            discount: 40.00m);
        _repository.Seed(pending);
        _repository.OnTryUpdate = (_, _, _) => false;

        var result = await _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        result.Outcome.Should().Be(ProcessAnticipationOutcome.AlreadyProcessed);
        _repository.TryUpdateCallCount.Should().Be(1);
    }

    [TestCase(60, "40.00", ProcessAnticipationOutcome.Approved)]
    [TestCase(-1, "12.34", ProcessAnticipationOutcome.Rejected)]
    public async Task HandleAsync_PreservesStoredDiscountForBothApprovedAndRejected(
        int daysFromToday,
        string discountText,
        ProcessAnticipationOutcome expectedOutcome)
    {
        decimal expectedDiscount = decimal.Parse(discountText, CultureInfo.InvariantCulture);
        var pending = CreateStoredRequest(
            dueDate: Today.AddDays(daysFromToday),
            status: AnticipationStatus.Pending,
            discount: expectedDiscount);
        _repository.Seed(pending);

        var result = await _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        result.Outcome.Should().Be(expectedOutcome);
        var stored = _repository.FindStored("seller-1", "rec-1");
        stored.Should().NotBeNull();
        stored!.Discount.Should().Be(new Money(expectedDiscount));
    }

    [Test]
    public async Task HandleAsync_WhenRequestDoesNotExist_ThrowsAndDoesNotCallTryUpdate()
    {
        Func<Task> act = () => _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "missing-rec"));

        await act.Should().ThrowAsync<InvalidOperationException>();
        _repository.TryUpdateCallCount.Should().Be(0);
    }

    [Test]
    public async Task HandleAsync_WhenGetAsyncThrows_PropagatesSameException()
    {
        var expectedException = new InvalidOperationException("Database read failed");
        _repository.GetException = expectedException;

        Func<Task> act = () => _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();
        thrown.Which.Should().BeSameAs(expectedException);
        _repository.TryUpdateCallCount.Should().Be(0);
    }

    [Test]
    public async Task HandleAsync_WhenTryUpdateStatusAsyncThrows_PropagatesSameException()
    {
        var expectedException = new InvalidOperationException("Database write failed");
        var pending = CreateStoredRequest(
            dueDate: Today.AddDays(60),
            status: AnticipationStatus.Pending,
            discount: 40.00m);
        _repository.Seed(pending);
        _repository.TryUpdateException = expectedException;

        Func<Task> act = () => _service.HandleAsync(new ProcessAnticipationRequestCommand("seller-1", "rec-1"));

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();
        thrown.Which.Should().BeSameAs(expectedException);
    }

    private static AnticipationRequest CreateStoredRequest(
        DateOnly dueDate,
        AnticipationStatus status,
        decimal discount)
    {
        return AnticipationRequest.Restore(
            "seller-1",
            "rec-1",
            new Money(1000m),
            dueDate,
            status,
            new Money(discount),
            FixedUtcNow.AddMinutes(-5));
    }

    private sealed class InMemoryRequestRepository : IRequestRepository
    {
        private readonly Dictionary<(string SellerId, string ReceivableId), AnticipationRequest> _items = new();

        public int TryUpdateCallCount { get; private set; }
        public Func<string, string, AnticipationStatus, bool>? OnTryUpdate { get; set; }
        public Exception? GetException { get; set; }
        public Exception? TryUpdateException { get; set; }

        public void Seed(AnticipationRequest request)
        {
            _items[(request.SellerId, request.ReceivableId)] = Clone(request);
        }

        public AnticipationRequest? FindStored(string sellerId, string receivableId) =>
            _items.TryGetValue((sellerId, receivableId), out var stored) ? Clone(stored) : null;

        public Task<bool> TryAddAsync(AnticipationRequest request, CancellationToken cancellationToken = default)
        {
            var key = (request.SellerId, request.ReceivableId);
            if (_items.ContainsKey(key))
            {
                return Task.FromResult(false);
            }

            _items[key] = Clone(request);
            return Task.FromResult(true);
        }

        public Task<AnticipationRequest?> GetAsync(
            string sellerId,
            string receivableId,
            CancellationToken cancellationToken = default)
        {
            if (GetException is not null)
            {
                return Task.FromException<AnticipationRequest?>(GetException);
            }

            return Task.FromResult(
                _items.TryGetValue((sellerId, receivableId), out var stored)
                    ? Clone(stored)
                    : null);
        }

        public Task<bool> TryUpdateStatusAsync(
            string sellerId,
            string receivableId,
            AnticipationStatus newStatus,
            CancellationToken cancellationToken = default)
        {
            TryUpdateCallCount++;

            if (TryUpdateException is not null)
            {
                return Task.FromException<bool>(TryUpdateException);
            }

            if (OnTryUpdate is not null && !OnTryUpdate(sellerId, receivableId, newStatus))
            {
                return Task.FromResult(false);
            }

            var key = (sellerId, receivableId);
            if (!_items.TryGetValue(key, out var stored) || stored.Status != AnticipationStatus.Pending)
            {
                return Task.FromResult(false);
            }

            // Rebuild with Restore so only Status changes and Discount/other fields remain untouched.
            _items[key] = AnticipationRequest.Restore(
                stored.SellerId,
                stored.ReceivableId,
                stored.FaceValue,
                stored.DueDate,
                newStatus,
                stored.Discount,
                stored.CreatedAt);

            return Task.FromResult(true);
        }

        // Return fresh instances so in-memory Process(today) cannot mutate stored state without TryUpdateStatusAsync.
        private static AnticipationRequest Clone(AnticipationRequest source) =>
            AnticipationRequest.Restore(
                source.SellerId,
                source.ReceivableId,
                source.FaceValue,
                source.DueDate,
                source.Status,
                source.Discount,
                source.CreatedAt);
    }
}
