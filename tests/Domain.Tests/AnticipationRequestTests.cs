using System.Globalization;
using Domain;
using FluentAssertions;

namespace Domain.Tests;

[TestFixture]
public class AnticipationRequestTests
{
    private static readonly DateOnly Today = new(2026, 12, 17);
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void Create_WithValidInput_CreatesPendingRequestWithDiscountAndAllFields()
    {
        var dueDate = Today.AddDays(60);
        var faceValue = new Money(1000m);

        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            faceValue,
            dueDate,
            0.02m,
            Today,
            CreatedAt);

        request.SellerId.Should().Be("seller-1");
        request.ReceivableId.Should().Be("rec-1");
        request.FaceValue.Should().Be(faceValue);
        request.DueDate.Should().Be(dueDate);
        request.Status.Should().Be(AnticipationStatus.Pending);
        request.Discount.Should().Be(new Money(40.00m));
        request.CreatedAt.Should().Be(CreatedAt);
    }

    [Test]
    public void Validate_WithValidInput_ReturnsEmptyList()
    {
        Action act = () =>
        {
            var errors = AnticipationRequest.Validate(
                "seller-1",
                "rec-1",
                new Money(1000m),
                Today.AddDays(30),
                Today);

            errors.Should().BeEmpty();
        };

        act.Should().NotThrow();
    }

    [TestCase("0")]
    [TestCase("-1")]
    public void Validate_WhenFaceValueIsNotPositive_ReturnsFaceValueNotPositive(string faceValueText)
    {
        var faceValue = new Money(decimal.Parse(faceValueText, CultureInfo.InvariantCulture));

        var errors = AnticipationRequest.Validate(
            "seller-1",
            "rec-1",
            faceValue,
            Today.AddDays(30),
            Today);

        errors.Should().ContainSingle().Which.Should().Be(ValidationError.FaceValueNotPositive);
    }

    [Test]
    public void Validate_WhenDueDateIsYesterday_ReturnsDueDateInThePast()
    {
        var errors = AnticipationRequest.Validate(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today.AddDays(-1),
            Today);

        errors.Should().ContainSingle().Which.Should().Be(ValidationError.DueDateInThePast);
    }

    [Test]
    public void Create_WhenDueDateIsToday_IsValidWithZeroDiscount()
    {
        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today,
            0.02m,
            Today,
            CreatedAt);

        request.Status.Should().Be(AnticipationStatus.Pending);
        request.Discount.Should().Be(new Money(0.00m));
    }

    [TestCase(0, true)]
    [TestCase(180, true)]
    [TestCase(181, false)]
    public void Validate_RespectsTermBoundaries(int daysOffset, bool expectedValid)
    {
        var errors = AnticipationRequest.Validate(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today.AddDays(daysOffset),
            Today);

        if (expectedValid)
        {
            errors.Should().BeEmpty();
        }
        else
        {
            errors.Should().ContainSingle().Which.Should().Be(ValidationError.TermTooLong);
        }
    }

    [Test]
    public void Validate_WhenFaceValueIsZeroAndDueDateInThePast_ReturnsBothErrors()
    {
        var errors = AnticipationRequest.Validate(
            "seller-1",
            "rec-1",
            new Money(0m),
            Today.AddDays(-1),
            Today);

        errors.Should().BeEquivalentTo(
        [
            ValidationError.FaceValueNotPositive,
            ValidationError.DueDateInThePast
        ]);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void Validate_WhenSellerIdIsBlankOrNull_ReturnsSellerIdRequired(string? sellerId)
    {
        var errors = AnticipationRequest.Validate(
            sellerId,
            "rec-1",
            new Money(1000m),
            Today.AddDays(10),
            Today);

        errors.Should().ContainSingle().Which.Should().Be(ValidationError.SellerIdRequired);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void Validate_WhenReceivableIdIsBlankOrNull_ReturnsReceivableIdRequired(string? receivableId)
    {
        var errors = AnticipationRequest.Validate(
            "seller-1",
            receivableId,
            new Money(1000m),
            Today.AddDays(10),
            Today);

        errors.Should().ContainSingle().Which.Should().Be(ValidationError.ReceivableIdRequired);
    }

    [Test]
    public void Create_WithInvalidInput_ThrowsDomainValidationExceptionWithErrors()
    {
        Action act = () => AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(0m),
            Today.AddDays(-1),
            0.02m,
            Today,
            CreatedAt);

        var exception = act.Should().Throw<DomainValidationException>().Which;
        exception.Errors.Should().BeEquivalentTo(
        [
            ValidationError.FaceValueNotPositive,
            ValidationError.DueDateInThePast
        ]);
        exception.Message.Should().Contain("FaceValueNotPositive");
        exception.Message.Should().Contain("DueDateInThePast");
    }

    [Test]
    public void Process_WhenPendingAndStillValid_ApprovesAndReturnsTrueAndKeepsDiscount()
    {
        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today.AddDays(60),
            0.02m,
            Today,
            CreatedAt);

        bool changed = request.Process(Today);

        changed.Should().BeTrue();
        request.Status.Should().Be(AnticipationStatus.Approved);
        request.Discount.Should().Be(new Money(40.00m));
    }

    [Test]
    public void Process_WhenDueDateRollsIntoThePast_RejectsAndReturnsTrueAndKeepsDiscount()
    {
        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today,
            0.02m,
            Today,
            CreatedAt);

        bool changed = request.Process(Today.AddDays(1));

        changed.Should().BeTrue();
        request.Status.Should().Be(AnticipationStatus.Rejected);
        request.Discount.Should().Be(new Money(0.00m));
    }

    [Test]
    public void Process_WhenCalledTwice_SecondCallReturnsFalseAndDoesNotChangeState()
    {
        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today.AddDays(60),
            0.02m,
            Today,
            CreatedAt);

        bool first = request.Process(Today);
        bool second = request.Process(Today);

        first.Should().BeTrue();
        second.Should().BeFalse();
        request.Status.Should().Be(AnticipationStatus.Approved);
        request.Discount.Should().Be(new Money(40.00m));
    }

    [Test]
    public void Process_WhenAlreadyApprovedAndNowPastDue_ReturnsFalseAndStaysApproved()
    {
        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today.AddDays(10),
            0.02m,
            Today,
            CreatedAt);
        request.Process(Today);

        bool changed = request.Process(Today.AddDays(11));

        changed.Should().BeFalse();
        request.Status.Should().Be(AnticipationStatus.Approved);
    }

    [Test]
    public void Process_WhenAlreadyRejected_ReturnsFalseAndStaysRejectedAndKeepsDiscount()
    {
        var request = AnticipationRequest.Create(
            "seller-1",
            "rec-1",
            new Money(1000m),
            Today,
            0.02m,
            Today,
            CreatedAt);
        request.Process(Today.AddDays(1));

        bool changed = request.Process(Today.AddDays(2));

        changed.Should().BeFalse();
        request.Status.Should().Be(AnticipationStatus.Rejected);
        request.Discount.Should().Be(new Money(0.00m));
    }

    [Test]
    public void Restore_WithRejectedPastDueRequest_DoesNotThrowAndPreservesAllFields()
    {
        var pastDueDate = Today.AddDays(-5);
        var faceValue = new Money(1000m);
        var discount = new Money(20.00m);

        var request = AnticipationRequest.Restore(
            "seller-1",
            "rec-1",
            faceValue,
            pastDueDate,
            AnticipationStatus.Rejected,
            discount,
            CreatedAt);

        request.SellerId.Should().Be("seller-1");
        request.ReceivableId.Should().Be("rec-1");
        request.FaceValue.Should().Be(faceValue);
        request.DueDate.Should().Be(pastDueDate);
        request.Status.Should().Be(AnticipationStatus.Rejected);
        request.Discount.Should().Be(discount);
        request.CreatedAt.Should().Be(CreatedAt);
    }
}
