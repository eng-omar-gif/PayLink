using PayLink.Domain.Common;

namespace PayLink.UnitTests;

public class MoneyTests
{
    [Fact]
    public void Adding_fee_to_bill_gives_exact_total()
    {
        Assert.Equal(new Money(352.50m), new Money(350.00m) + new Money(2.50m));
    }

    [Fact]
    public void Percentage_fee_rounds_half_away_from_zero()
    {
        Assert.Equal(0.76m, (new Money(50.50m) * 0.015m).Amount);
    }

    [Fact]
    public void Decimal_arithmetic_has_no_floating_point_error()
    {
        Assert.Equal(0.30m, (new Money(0.10m) + new Money(0.20m)).Amount);
    }
}
