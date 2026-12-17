using System.Globalization;
using Domain;
using FluentAssertions;

namespace Domain.Tests;

[TestFixture]
public class DiscountCalculatorTests
{
    // String literals keep exact decimal values in [TestCase] because C# attributes do not allow decimal literals.
    [TestCase("1000", "0.02", 60, "40.00")]
    [TestCase("1000", "0.02", 30, "20.00")]
    [TestCase("1000", "0.02", 0, "0.00")]
    [TestCase("1000", "0.02", 180, "120.00")]
    [TestCase("100", "0.02", 1, "0.07")]
    [TestCase("1.25", "0.1", 30, "0.13")]
    public void Calculate_ComputesSimpleInterestDiscount(
        string faceValueText,
        string monthlyRateText,
        int daysToDue,
        string expectedText)
    {
        var faceValue = new Money(decimal.Parse(faceValueText, CultureInfo.InvariantCulture));
        var monthlyRate = decimal.Parse(monthlyRateText, CultureInfo.InvariantCulture);
        var expected = new Money(decimal.Parse(expectedText, CultureInfo.InvariantCulture));

        var discount = DiscountCalculator.Calculate(faceValue, monthlyRate, daysToDue);

        discount.Should().Be(expected);
    }

    [Test]
    public void Calculate_WhenDaysToDueIsNegative_ThrowsArgumentOutOfRangeException()
    {
        Action act = () => DiscountCalculator.Calculate(new Money(1000m), 0.02m, -1);

        act.Should().Throw<ArgumentOutOfRangeException>()
            .WithParameterName("daysToDue");
    }

    [Test]
    public void Calculate_WhenMonthlyRateIsNegative_ThrowsArgumentOutOfRangeException()
    {
        Action act = () => DiscountCalculator.Calculate(new Money(1000m), -0.01m, 30);

        act.Should().Throw<ArgumentOutOfRangeException>()
            .WithParameterName("monthlyRate");
    }
}
