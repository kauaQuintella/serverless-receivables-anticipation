using Domain;
using FluentAssertions;

namespace Domain.Tests;

[TestFixture]
public class MoneyTests
{
    [Test]
    public void Constructor_RoundsPositiveHalfAwayFromZero()
    {
        var money = new Money(10.005m);

        money.Amount.Should().Be(10.01m);
    }

    [Test]
    public void Constructor_RoundsNegativeHalfAwayFromZero()
    {
        var money = new Money(-10.005m);

        money.Amount.Should().Be(-10.01m);
    }

    [Test]
    public void Equals_UsesValueEquality()
    {
        var a = new Money(10m);
        var b = new Money(10.00m);

        a.Should().Be(b);
        (a == b).Should().BeTrue();
    }

    [Test]
    public void Constructor_AllowsZeroAndNegativeAmounts()
    {
        Action createZero = () => _ = new Money(0m);
        Action createNegative = () => _ = new Money(-5m);

        createZero.Should().NotThrow();
        createNegative.Should().NotThrow();
    }
}
