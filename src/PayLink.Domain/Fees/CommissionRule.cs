using PayLink.Domain.Payments;

namespace PayLink.Domain.Fees;

/// <summary>Commission policy applied only after a payment has completed successfully.</summary>
public sealed class CommissionRule(decimal rate = 0.40m)
{
    public decimal Rate { get; } = rate is >= 0m and <= 1m ? rate : throw new ArgumentOutOfRangeException(nameof(rate));

    /// <summary>Calculates the rounded commission for a completed payment's actual charged fee.</summary>
    public decimal Calculate(decimal chargedFee, PaymentState paymentStatus)
    {
        if (chargedFee < 0m || decimal.Round(chargedFee, 2) != chargedFee)
        {
            throw new ArgumentOutOfRangeException(nameof(chargedFee));
        }

        return paymentStatus == PaymentState.Completed
            ? decimal.Round(chargedFee * Rate, 2, MidpointRounding.AwayFromZero)
            : 0m;
    }
}
