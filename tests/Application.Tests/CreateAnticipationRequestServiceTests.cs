using System.Globalization;
using Application;
using Domain;
using FluentAssertions;
using NSubstitute;

namespace Application.Tests;

[TestFixture]
public class CreateAnticipationRequestServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(FixedUtcNow.UtcDateTime);

    private IRequestRepository _repository = null!;
    private IRequestPublisher _publisher = null!;
    private FakeClock _clock = null!;
    private AnticipationOptions _options = null!;
    private CreateAnticipationRequestService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<IRequestRepository>();
        _publisher = Substitute.For<IRequestPublisher>();
        _clock = new FakeClock(FixedUtcNow);
        _options = new AnticipationOptions { MonthlyRate = 0.02m };
        _service = new CreateAnticipationRequestService(_repository, _publisher, _clock, _options);
    }

    [Test]
    public async Task HandleAsync_WithValidRequest_ReturnsCreatedPendingRequestWithDiscountAndClockTimestamp()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today.AddDays(60));

        var result = await _service.HandleAsync(command);

        result.Outcome.Should().Be(CreateAnticipationOutcome.Created);
        result.Errors.Should().BeEmpty();
        result.Request.Should().NotBeNull();
        result.Request!.SellerId.Should().Be("seller-1");
        result.Request.ReceivableId.Should().Be("rec-1");
        result.Request.FaceValue.Should().Be(new Money(1000m));
        result.Request.DueDate.Should().Be(Today.AddDays(60));
        result.Request.Status.Should().Be(AnticipationStatus.Pending);
        result.Request.Discount.Should().Be(new Money(40.00m));
        result.Request.CreatedAt.Should().Be(FixedUtcNow);
    }

    [Test]
    public async Task HandleAsync_WithValidRequest_SavesAndPublishesIdsOnceInOrder()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today.AddDays(60));

        await _service.HandleAsync(command);

        await _repository.Received(1).TryAddAsync(
            Arg.Is<AnticipationRequest>(r => r.SellerId == "seller-1" && r.ReceivableId == "rec-1"),
            Arg.Any<CancellationToken>());
        await _publisher.Received(1).PublishAsync("seller-1", "rec-1", Arg.Any<CancellationToken>());

        Received.InOrder(() =>
        {
            _ = _repository.TryAddAsync(
                Arg.Is<AnticipationRequest>(r => r.SellerId == "seller-1" && r.ReceivableId == "rec-1"),
                Arg.Any<CancellationToken>());
            _ = _publisher.PublishAsync("seller-1", "rec-1", Arg.Any<CancellationToken>());
        });
    }

    [Test]
    public async Task HandleAsync_WhenDueDateIsToday_ReturnsCreatedWithZeroDiscount()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today);

        var result = await _service.HandleAsync(command);

        result.Outcome.Should().Be(CreateAnticipationOutcome.Created);
        result.Request.Should().NotBeNull();
        result.Request!.Discount.Should().Be(new Money(0.00m));
        result.Request.Status.Should().Be(AnticipationStatus.Pending);
    }

    [TestCase("", "rec-1", "1000", 30, ValidationError.SellerIdRequired)]
    [TestCase("   ", "rec-1", "1000", 30, ValidationError.SellerIdRequired)]
    [TestCase(null, "rec-1", "1000", 30, ValidationError.SellerIdRequired)]
    [TestCase("seller-1", "", "1000", 30, ValidationError.ReceivableIdRequired)]
    [TestCase("seller-1", "   ", "1000", 30, ValidationError.ReceivableIdRequired)]
    [TestCase("seller-1", null, "1000", 30, ValidationError.ReceivableIdRequired)]
    [TestCase("seller-1", "rec-1", "0", 30, ValidationError.FaceValueNotPositive)]
    [TestCase("seller-1", "rec-1", "-10", 30, ValidationError.FaceValueNotPositive)]
    [TestCase("seller-1", "rec-1", "1000", -1, ValidationError.DueDateInThePast)]
    [TestCase("seller-1", "rec-1", "1000", 181, ValidationError.TermTooLong)]
    public async Task HandleAsync_WithInvalidInput_ReturnsInvalidAndDoesNotCallRepositoryOrPublisher(
        string? sellerId,
        string? receivableId,
        string faceValueText,
        int daysOffset,
        ValidationError expectedError)
    {
        decimal faceValue = decimal.Parse(faceValueText, CultureInfo.InvariantCulture);
        var command = new CreateAnticipationRequestCommand(
            sellerId,
            receivableId,
            faceValue,
            Today.AddDays(daysOffset));

        var result = await _service.HandleAsync(command);

        result.Outcome.Should().Be(CreateAnticipationOutcome.Invalid);
        result.Request.Should().BeNull();
        result.Errors.Should().ContainSingle().Which.Should().Be(expectedError);

        await _repository.DidNotReceiveWithAnyArgs()
            .TryAddAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs()
            .GetAsync(default!, default!, default);
        await _publisher.DidNotReceiveWithAnyArgs()
            .PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_WithMultipleInvalidFields_ReturnsAllValidationErrorsAndCallsNothing()
    {
        var command = new CreateAnticipationRequestCommand(
            "",
            "   ",
            0m,
            Today.AddDays(-1));

        var result = await _service.HandleAsync(command);

        result.Outcome.Should().Be(CreateAnticipationOutcome.Invalid);
        result.Request.Should().BeNull();
        result.Errors.Should().BeEquivalentTo(
        [
            ValidationError.SellerIdRequired,
            ValidationError.ReceivableIdRequired,
            ValidationError.FaceValueNotPositive,
            ValidationError.DueDateInThePast
        ]);

        await _repository.DidNotReceiveWithAnyArgs()
            .TryAddAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs()
            .GetAsync(default!, default!, default);
        await _publisher.DidNotReceiveWithAnyArgs()
            .PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_WhenRequestAlreadyExists_ReturnsStoredRequestAndDoesNotPublish()
    {
        var storedRequest = AnticipationRequest.Restore(
            "seller-1",
            "rec-1",
            new Money(500m),
            Today.AddDays(30),
            AnticipationStatus.Pending,
            new Money(10.00m),
            FixedUtcNow.AddMinutes(-5));

        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _repository.GetAsync("seller-1", "rec-1", Arg.Any<CancellationToken>())
            .Returns(storedRequest);

        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today.AddDays(60));

        var result = await _service.HandleAsync(command);

        result.Outcome.Should().Be(CreateAnticipationOutcome.AlreadyExists);
        result.Errors.Should().BeEmpty();
        result.Request.Should().BeSameAs(storedRequest);
        result.Request!.FaceValue.Should().Be(new Money(500m));

        await _repository.Received(1).GetAsync("seller-1", "rec-1", Arg.Any<CancellationToken>());
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_WhenDuplicateReportedButGetReturnsNull_Throws()
    {
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _repository.GetAsync("seller-1", "rec-1", Arg.Any<CancellationToken>())
            .Returns((AnticipationRequest?)null);

        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today.AddDays(60));

        Func<Task> act = () => _service.HandleAsync(command);

        await act.Should().ThrowAsync<InvalidOperationException>();
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_WhenPublisherThrows_PropagatesSameExceptionAfterSavingOnce()
    {
        var expectedException = new InvalidOperationException("Queue unavailable");
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(true);
        _publisher.PublishAsync("seller-1", "rec-1", Arg.Any<CancellationToken>())
            .Returns(Task.FromException(expectedException));

        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today.AddDays(60));

        Func<Task> act = () => _service.HandleAsync(command);

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();
        thrown.Which.Should().BeSameAs(expectedException);
        await _repository.Received(1).TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_WhenRepositoryTryAddThrows_PropagatesExceptionAndDoesNotPublish()
    {
        var expectedException = new InvalidOperationException("Database unavailable");
        _repository.TryAddAsync(Arg.Any<AnticipationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<bool>(expectedException));

        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            Today.AddDays(60));

        Func<Task> act = () => _service.HandleAsync(command);

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>();
        thrown.Which.Should().BeSameAs(expectedException);
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    [Test]
    public async Task HandleAsync_UsesUtcDateFromClock_RejectsYesterdayAfterMidnightUtc()
    {
        _clock.UtcNow = new DateTimeOffset(2026, 12, 18, 0, 0, 1, TimeSpan.Zero);
        var command = new CreateAnticipationRequestCommand(
            "seller-1",
            "rec-1",
            1000m,
            new DateOnly(2026, 12, 17));

        var result = await _service.HandleAsync(command);

        result.Outcome.Should().Be(CreateAnticipationOutcome.Invalid);
        result.Errors.Should().ContainSingle().Which.Should().Be(ValidationError.DueDateInThePast);
        await _repository.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync(default!, default!, default);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }
}
