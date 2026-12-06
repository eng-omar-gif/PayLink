namespace PayLink.Domain.Common;

/// <summary>Exact-decimal money in EGP. Never float or double. Rounded to 2 decimals, half away from zero.</summary>
public readonly record struct Money
{
    public decimal Amount { get; }

    public Money(decimal amount)
    {
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public static Money Zero => new(0m);

    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount);

    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount);

    public static Money operator *(Money a, decimal factor) => new(a.Amount * factor);

    public override string ToString() => $"{Amount:0.00} EGP";
}
