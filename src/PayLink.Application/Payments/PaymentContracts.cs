using PayLink.Application.Common;
using PayLink.Domain.Payments;
using PayLink.Domain.Wallet;

namespace PayLink.Application.Payments;

public sealed record BillInquiryRequest(Guid CustomerId, string BillerCode, string ServiceCode,
    IReadOnlyDictionary<string, string?> CustomerInputs, decimal? CustomerAmount = null);
public sealed record BillInquiryResult(Guid QuoteId, string BillerCode, string ServiceCode,
    decimal PrincipalAmount, decimal ServiceFee, decimal TotalAmount, string Currency,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);
public sealed record ExecutePaymentRequest(Guid CustomerId, Guid QuoteId, string IdempotencyKey, Guid? AgentId = null, string? AgentConsentReference = null);
public sealed record PaymentResult(Guid PaymentId, string PaymentReference, PaymentState Status,
    decimal PrincipalAmount, decimal FeeAmount, decimal TotalAmount, string Currency,
    string? BillerTransactionReference, string? FailureReason, DateTimeOffset UpdatedAt);
public sealed record PaymentHistoryItem(PaymentState? From, PaymentState To, DateTimeOffset ChangedAt, string? Reason);
public sealed record PaymentDetails(PaymentResult Payment, IReadOnlyList<PaymentHistoryItem> History, Guid CustomerId = default);
public sealed record AdminPaymentSummary(Guid PaymentId, string PaymentReference, Guid CustomerId,
    string BillerCode, string ServiceCode, PaymentState Status, decimal PrincipalAmount, decimal FeeAmount,
    decimal TotalAmount, string Currency, HoldStatus? FundsHoldStatus, string? FailureReason, string? LastStateReason,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record PaymentStatusQuery(string PaymentReference, string AdapterKey);
public sealed record AdminDailyBillerTotals(string BillerCode, int PaymentCount, decimal FeesEarned,
    decimal CommissionsPaid, int FailedCount);

/// <summary>Payment use cases exposed to the API and inter-module callers.</summary>
public interface IPaymentService
{
    Task<OperationResult<BillInquiryResult>> InquireAsync(BillInquiryRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<PaymentResult>> ExecuteAsync(ExecutePaymentRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult<PaymentResult>> ApprovePaymentAsync(string paymentReference, Guid administratorId, CancellationToken cancellationToken = default);
    Task<OperationResult<PaymentResult>> RejectPaymentAsync(string paymentReference, Guid administratorId, string reason, CancellationToken cancellationToken = default);
    Task<PaymentDetails?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default);
}

/// <summary>Payment and quote persistence boundary; implementations own relational uniqueness and transactions.</summary>
public interface IPaymentRepository
{
    Task<PaymentQuote?> GetQuoteAsync(Guid quoteId, CancellationToken cancellationToken);
    Task AddQuoteAsync(PaymentQuote quote, CancellationToken cancellationToken);
    Task<IdempotencyRecord?> GetIdempotencyAsync(Guid customerId, string operation, string key, CancellationToken cancellationToken);
    Task<Payment?> GetPaymentAsync(Guid paymentId, CancellationToken cancellationToken);
    Task ReloadPaymentAsync(Payment payment, CancellationToken cancellationToken);
    Task<Payment?> GetByReferenceAsync(string reference, CancellationToken cancellationToken);
    Task<Payment?> GetPersistedByReferenceAsync(string reference, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentStatusQuery>> ListDueForStatusRequeryAsync(DateTimeOffset at, int take, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminDailyBillerTotals>> GetDailyTotalsAsync(DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminPaymentSummary>> ListRecentForAdminAsync(int take, CancellationToken cancellationToken);
    Task<decimal> GetDailyPrincipalExposureAsync(Guid customerId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
    Task<int> CountDistinctAttemptsSinceAsync(Guid customerId, DateTimeOffset since, CancellationToken cancellationToken);
    Task<DateTimeOffset?> GetVelocityBlockExpiryAsync(Guid customerId, DateTimeOffset at, CancellationToken cancellationToken);
    Task AddVelocityBlockAsync(PayLink.Domain.Payments.PaymentVelocityBlock block, CancellationToken cancellationToken);
    Task CreatePaymentAsync(Payment payment, IdempotencyRecord idempotency, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record FraudRuleSettings(decimal MinimumPayment = 5m, decimal MaximumPayment = 10000m,
    int VelocityMaximumAttempts = 5, int VelocityWindowSeconds = 60, int VelocityBlockMinutes = 10,
    decimal BasicDailyLimit = 5000m, decimal VerifiedDailyLimit = 30000m);
public sealed record FraudAssessmentRequest(Guid CustomerId, bool AccountActive, decimal PrincipalAmount,
    decimal DailyExposure, int RecentDistinctAttempts, DateTimeOffset? VelocityBlockedUntil, DateTimeOffset EvaluatedAt,
    bool IsIdempotentReplay = false);
public sealed record FraudAssessment(bool Allowed, string? RejectionCode, string? RejectionReason,
    bool ShouldCreateVelocityBlock = false, DateTimeOffset? VelocityBlockedUntil = null);
public sealed record PaymentProcessingSettings(TimeSpan BillerTimeout);

/// <summary>Assesses a payment before wallet funds are held.</summary>
public interface IFraudCheckService
{
    FraudAssessment Assess(FraudAssessmentRequest request, PayLink.Domain.Accounts.VerificationLevel verificationLevel);
}

/// <summary>Applies principal-based single, daily and rolling velocity limits.</summary>
public sealed class FraudCheckService(FraudRuleSettings rules, PayLink.Application.Accounts.IDailyPaymentLimitPolicy? dailyLimitPolicy = null) : IFraudCheckService
{
    public FraudAssessment Assess(FraudAssessmentRequest request, PayLink.Domain.Accounts.VerificationLevel verificationLevel)
    {
        if (!request.AccountActive)
        {
            return Block("account_inactive", "This account cannot make payments.");
        }

        if (request.VelocityBlockedUntil > request.EvaluatedAt)
        {
            return Block("velocity_block", "Payment activity is temporarily blocked.");
        }

        if (request.PrincipalAmount < rules.MinimumPayment)
        {
            return Block("below_minimum", $"Minimum payment is {rules.MinimumPayment:0.00} EGP.");
        }

        if (request.PrincipalAmount > rules.MaximumPayment)
        {
            return Block("above_single_limit", $"Single-payment maximum is {rules.MaximumPayment:0.00} EGP.");
        }

        var dailyLimit = dailyLimitPolicy?.GetLimit(verificationLevel)
            ?? (verificationLevel == PayLink.Domain.Accounts.VerificationLevel.Verified ? rules.VerifiedDailyLimit : rules.BasicDailyLimit);
        if (request.DailyExposure + request.PrincipalAmount > dailyLimit)
        {
            return Block("daily_limit_exceeded", $"Daily limit {dailyLimit:0.00} EGP exceeded.");
        }

        if (!request.IsIdempotentReplay && request.RecentDistinctAttempts >= rules.VelocityMaximumAttempts)
        {
            return new(false, "velocity_block", "Payment activity is temporarily blocked.", true, request.EvaluatedAt.AddMinutes(rules.VelocityBlockMinutes));
        }

        return new(true, null, null);
    }

    private static FraudAssessment Block(string code, string reason) => new(false, code, reason);
}
