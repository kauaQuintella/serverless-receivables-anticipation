namespace Domain;

public static class DiscountCalculator
{
    private const decimal DaysPerMonth = 30m;

    public static Money Calculate(Money faceValue, decimal monthlyRate, int daysToDue)
    {
        if (daysToDue < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(daysToDue), daysToDue, "Days to due cannot be negative.");
        }

        if (monthlyRate < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyRate), monthlyRate, "Monthly rate cannot be negative.");
        }

        // Multiply before dividing by DaysPerMonth and keep as decimal so rounding happens only once inside Money.
        decimal rawDiscount = faceValue.Amount * monthlyRate * daysToDue / DaysPerMonth;
        return new Money(rawDiscount);
    }
}
