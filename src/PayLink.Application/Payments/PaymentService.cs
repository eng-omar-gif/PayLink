using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PayLink.Application.Accounts;
using PayLink.Application.Catalog;
using PayLink.Application.Common;
using PayLink.Application.Fees;
using PayLink.Application.Integrations;
using PayLink.Application.Persistence;
using PayLink.Application.Wallet;
using PayLink.Domain.Accounts;
using PayLink.Domain.Payments;
using PayLink.Application.Notifications;
namespace PayLink.Application.Payments;

/// <summary>Coordinates inquiry, quote acceptance, wallet reservation and biller payment outcomes.</summary>
public sealed class PaymentService(
    IAccountRepository accounts,
    IBillerCatalogService catalog,
    IBillerAdapterRegistry adapters,
    IFeeService fees,
    IFraudCheckService fraud,
    IPaymentRepository payments,
    IWalletService wallets,
    PaymentProcessingSettings processingSettings,
    TimeProvider timeProvider,
    INotificationService notifications) : IPaymentService, ITopUpNetPaymentOutcomeHandler
{
    private const string Operation = "BillPayment";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OperationResult<BillInquiryResult>> InquireAsync(BillInquiryRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CustomerId == Guid.Empty || request.CustomerInputs is null)
            return OperationResult<BillInquiryResult>.Failure("invalid_request", "Customer and bill details are required.");
        var customer = await accounts.GetCustomerAsync(request.CustomerId, cancellationToken);
        if (customer is null) return OperationResult<BillInquiryResult>.Failure("customer_not_found", "Customer was not found.");
        if (customer.Status != AccountStatus.Active) return OperationResult<BillInquiryResult>.Failure("account_inactive", "This account cannot make payments.");
        var validated = await catalog.ValidateNewOperationAsync(request.BillerCode, request.ServiceCode, request.CustomerInputs, cancellationToken);
        if (!validated.Succeeded) return OperationResult<BillInquiryResult>.Failure(validated.ErrorCode!, validated.Error!);
        var service = validated.Value!;
        decimal principal;
        string? inquiryReference = null;
        if (string.Equals(service.AmountMode, "CustomerAmount", StringComparison.OrdinalIgnoreCase))
        {
            if (request.CustomerAmount is not decimal amount)
                return OperationResult<BillInquiryResult>.Failure("amount_required", "A top-up amount is required.");
            principal = amount;
        }
        else
        {
            if (request.CustomerAmount.HasValue)
                return OperationResult<BillInquiryResult>.Failure("amount_not_allowed", "Utility payments use the bill amount returned by the biller.");
            var adapter = adapters.Find(service.AdapterKey);
            if (adapter is not IBillerInquiryAdapter inquiry)
                return OperationResult<BillInquiryResult>.Failure("inquiry_unavailable", "This biller does not provide a bill inquiry.");
            var result = await inquiry.InquireAsync(new(service.Code, request.CustomerInputs
                .Where(x => x.Value is not null).ToDictionary(x => x.Key, x => x.Value!, StringComparer.OrdinalIgnoreCase)), cancellationToken);
            if (!result.Succeeded || result.BillAmount is null)
                return OperationResult<BillInquiryResult>.Failure(result.ReasonCode ?? "bill_not_found", result.CustomerMessage ?? "The bill could not be found.");
            principal = result.BillAmount.Value;
            inquiryReference = result.BillerInquiryReference;
        }

        if (principal < service.MinimumAmount || principal > service.MaximumAmount || decimal.Round(principal, 2) != principal)
            return OperationResult<BillInquiryResult>.Failure("amount_out_of_range", "The bill amount is outside the configured service limits.");
        var now = timeProvider.GetUtcNow();
        FeeCalculationResult fee;
        try { fee = fees.CalculateFee(new(service.Code, service.BillerId, principal, now)); }
        catch (InvalidOperationException exception) { return OperationResult<BillInquiryResult>.Failure("fee_rule_unavailable", exception.Message); }
        var inputJson = JsonSerializer.Serialize(request.CustomerInputs.Where(x => x.Value is not null)
            .ToDictionary(x => x.Key, x => x.Value!, StringComparer.OrdinalIgnoreCase), JsonOptions);
        // Requirements define no quote expiry; the accepted fee snapshot therefore remains valid until used.
        var quote = new PaymentQuote(Guid.NewGuid(), request.CustomerId, service.BillerId, service.Id, service.BillerCode, service.Code, service.AdapterKey,
            principal, fee.BaseFee, fee.PromotionDiscount, fee.FeeAmount, fee.TotalAmount, fee.FeeRuleId,
            fee.PromotionId, inputJson, inquiryReference, now, DateTimeOffset.MaxValue);
        await payments.AddQuoteAsync(quote, cancellationToken);
        return OperationResult<BillInquiryResult>.Success(new(quote.Id, service.BillerCode, service.Code,
            principal, fee.FeeAmount, fee.TotalAmount, "EGP", now, quote.ExpiresAt));
    }

    public async Task<OperationResult<PaymentResult>> ExecuteAsync(ExecutePaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CustomerId == Guid.Empty || request.QuoteId == Guid.Empty || string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Trim().Length > 100)
            return OperationResult<PaymentResult>.Failure("invalid_request", "Customer, quote and idempotency key are required.");
        if (request.AgentId.HasValue)
            return OperationResult<PaymentResult>.Failure("agent_wallet_integration_unavailable", "Agent payments are unavailable until the account module exposes an agent commission wallet contract.");

        var key = request.IdempotencyKey.Trim();
        var quote = await payments.GetQuoteAsync(request.QuoteId, cancellationToken);
        if (quote is null || quote.CustomerId != request.CustomerId)
            return OperationResult<PaymentResult>.Failure("quote_not_found", "An accepted quote for this customer was not found.");
        var fingerprint = Fingerprint(request.CustomerId, quote, request.AgentId);
        var prior = await payments.GetIdempotencyAsync(request.CustomerId, Operation, key, cancellationToken);
        if (prior is not null)
        {
            if (!prior.Matches(fingerprint)) return OperationResult<PaymentResult>.Failure("idempotency_conflict", "This idempotency key is already bound to different payment details.");
            var existing = prior.PaymentId.HasValue ? await payments.GetPaymentAsync(prior.PaymentId.Value, cancellationToken) : null;
            return existing is null
                ? OperationResult<PaymentResult>.Failure("payment_processing", "The original payment is still being recorded.")
                : OperationResult<PaymentResult>.Success(Map(existing));
        }

        var customer = await accounts.GetCustomerAsync(request.CustomerId, cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (customer is null) return OperationResult<PaymentResult>.Failure("customer_not_found", "Customer was not found.");
        if (customer.Status != AccountStatus.Active) return OperationResult<PaymentResult>.Failure("account_inactive", "This account cannot make payments.");
        if (quote.Status != PaymentQuoteStatus.Offered || !quote.Accept(request.CustomerId, now))
            return OperationResult<PaymentResult>.Failure("quote_unavailable", "The quote is no longer available for payment.");
        IReadOnlyDictionary<string, string?> quoteInputs;
        try { quoteInputs = JsonSerializer.Deserialize<Dictionary<string, string?>>(quote.CustomerInputsJson, JsonOptions) ?? new(); }
        catch (JsonException) { return OperationResult<PaymentResult>.Failure("quote_invalid", "The saved quote details are unavailable."); }
        var activeService = await catalog.ValidateNewOperationAsync(quote.BillerCode, quote.ServiceCode, quoteInputs, cancellationToken);
        if (!activeService.Succeeded)
            return OperationResult<PaymentResult>.Failure(activeService.ErrorCode!, activeService.Error!);
        var adapter = adapters.Find(quote.AdapterKey);
        if (adapter is null)
            return OperationResult<PaymentResult>.Failure("adapter_unavailable", "The biller integration is not available; no money was held.");

        var reference = $"PL-{Guid.NewGuid():N}";
        var (from, to) = CairoDay(now);
        var exposure = await payments.GetDailyPrincipalExposureAsync(request.CustomerId, from, to, cancellationToken);
        var attempts = await payments.CountDistinctAttemptsSinceAsync(request.CustomerId, now.AddSeconds(-60), cancellationToken);
        var activeBlockUntil = await payments.GetVelocityBlockExpiryAsync(request.CustomerId, now, cancellationToken);
        var payment = new Payment(Guid.NewGuid(), reference, request.CustomerId, quote.BillerId, quote.ServiceId,
            quote.PrincipalAmount, quote.FeeAmount, "EGP", now, request.AgentId, quote.Id, key);
        var idempotency = new IdempotencyRecord(Guid.NewGuid(), request.CustomerId, Operation, key, fingerprint, now);
        idempotency.AssociatePayment(payment.Id);
        try { await payments.CreatePaymentAsync(payment, idempotency, cancellationToken); }
        catch (InvalidOperationException)
        {
            var concurrent = await payments.GetIdempotencyAsync(request.CustomerId, Operation, key, cancellationToken);
            if (concurrent is not null && concurrent.Matches(fingerprint) && concurrent.PaymentId is Guid existingId && await payments.GetPaymentAsync(existingId, cancellationToken) is Payment existing)
                return OperationResult<PaymentResult>.Success(Map(existing));
            return OperationResult<PaymentResult>.Failure("idempotency_conflict", "This idempotency key is already in use.");
        }
        await payments.SaveChangesAsync(cancellationToken); // Persist quote acceptance.

        var assessment = fraud.Assess(new(request.CustomerId, true, quote.PrincipalAmount, exposure, attempts, activeBlockUntil, now), customer.VerificationLevel);
        if (!assessment.Allowed)
        {
            if (assessment.ShouldCreateVelocityBlock && assessment.VelocityBlockedUntil is DateTimeOffset until)
                await payments.AddVelocityBlockAsync(new PaymentVelocityBlock(Guid.NewGuid(), request.CustomerId, now, until), cancellationToken);
            payment.TransitionTo(PaymentState.Rejected, timeProvider.GetUtcNow(), assessment.RejectionReason);
            idempotency.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Rejected, payment.UpdatedAt);
            await payments.SaveChangesAsync(cancellationToken);
            return OperationResult<PaymentResult>.Success(Map(payment));
        }

        var hold = await wallets.PlaceHoldAsync(new(request.CustomerId, reference, quote.TotalAmount, request.CustomerId), cancellationToken);
        if (!hold.Succeeded)
        {
            payment.TransitionTo(PaymentState.Rejected, timeProvider.GetUtcNow(), hold.Error ?? "Wallet hold failed.");
            idempotency.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Rejected, payment.UpdatedAt);
            await payments.SaveChangesAsync(cancellationToken);
            return OperationResult<PaymentResult>.Success(Map(payment));
        }

        payment.TransitionTo(PaymentState.FundsHeld, timeProvider.GetUtcNow(), walletHoldReference: reference);
        payment.TransitionTo(PaymentState.SentToBiller, timeProvider.GetUtcNow());
        await payments.SaveChangesAsync(cancellationToken);
        IReadOnlyDictionary<string, string> inputs;
        try { inputs = JsonSerializer.Deserialize<Dictionary<string, string>>(quote.CustomerInputsJson, JsonOptions) ?? new(); }
        catch (JsonException) { return await MarkUnknownAsync(payment, idempotency, "saved_inputs_unavailable", cancellationToken); }

        var billerCallStartedAt = timeProvider.GetUtcNow();
        BillerPaymentResult outcome;
        try { outcome = await adapter.PayAsync(new(quote.ServiceCode, reference, quote.PrincipalAmount, inputs), cancellationToken); }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            outcome = new(BillerPaymentOutcome.Unknown, "adapter_error", "Payment status is being checked.");
        }
        if (outcome.Outcome == BillerPaymentOutcome.Success)
        {
            var captured = await wallets.CaptureHoldAsync(request.CustomerId, reference, request.CustomerId, cancellationToken);
            if (!captured.Succeeded) return await MarkUnknownAsync(payment, idempotency, "capture_pending", cancellationToken);
            payment.TransitionTo(PaymentState.Completed, timeProvider.GetUtcNow(), billerTransactionReference: outcome.BillerTransactionReference);
            return await RecordFinalAsync(payment, idempotency, IdempotencyStatus.Completed, cancellationToken);
        }
        if (outcome.Outcome == BillerPaymentOutcome.Failed)
            return await FailAndReleaseAsync(payment, idempotency, outcome, cancellationToken);
        if (outcome.Outcome == BillerPaymentOutcome.Unknown)
            return await MarkUnknownAsync(payment, idempotency, outcome.CustomerMessage ?? outcome.ReasonCode, cancellationToken);

        // TopUpNet accepted is not completion. Respect the ten-second final-answer deadline.
        var remaining = processingSettings.BillerTimeout - (timeProvider.GetUtcNow() - billerCallStartedAt);
        if (remaining > TimeSpan.Zero) await Task.Delay(remaining, cancellationToken);
        await payments.ReloadPaymentAsync(payment, cancellationToken);
        if (payment.Status != PaymentState.SentToBiller)
            return OperationResult<PaymentResult>.Success(Map(payment));
        payment.TransitionTo(PaymentState.Unknown, timeProvider.GetUtcNow(), "biller_confirmation_timeout");
        idempotency.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Processing, payment.UpdatedAt);
        await payments.SaveChangesAsync(cancellationToken);
        return OperationResult<PaymentResult>.Success(Map(payment));
    }

    public async Task<PaymentDetails?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default)
    {
        var payment = await payments.GetByReferenceAsync(paymentReference, cancellationToken);
        return payment is null ? null : new(Map(payment), payment.History.Select(x => new PaymentHistoryItem(x.From, x.To, x.ChangedAt, x.Reason)).ToArray());
    }

    public async Task<PaymentOutcomeHandlingDisposition> ApplyFinalOutcomeOnceAsync(string paymentReference, BillerPaymentOutcome outcome, string? reasonCode, CancellationToken cancellationToken)
    {
        var payment = await payments.GetByReferenceAsync(paymentReference, cancellationToken);
        if (payment is null) return PaymentOutcomeHandlingDisposition.Unmatched;
        if (payment.Status is PaymentState.Completed or PaymentState.Failed or PaymentState.Refunded or PaymentState.Rejected)
            return PaymentOutcomeHandlingDisposition.AlreadyFinal;
        if (payment.Status is not (PaymentState.Unknown or PaymentState.SentToBiller))
            return PaymentOutcomeHandlingDisposition.AlreadyFinal;
        var idem = payment.IdempotencyKey is null ? null : await payments.GetIdempotencyAsync(payment.CustomerId, Operation, payment.IdempotencyKey, cancellationToken);
        if (outcome == BillerPaymentOutcome.Success)
        {
            var capture = await wallets.CaptureHoldAsync(payment.CustomerId, payment.Reference, payment.CustomerId, cancellationToken);
            if (!capture.Succeeded) return PaymentOutcomeHandlingDisposition.AlreadyFinal;
            payment.TransitionTo(PaymentState.Completed, timeProvider.GetUtcNow());
            if (idem is not null) idem.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Completed, payment.UpdatedAt);
        }
        else if (outcome == BillerPaymentOutcome.Failed)
        {
            payment.TransitionTo(PaymentState.Failed, timeProvider.GetUtcNow(), reasonCode);
            var release = await wallets.ReleaseHoldAsync(payment.CustomerId, payment.Reference, payment.CustomerId, cancellationToken);
            if (release.Succeeded) payment.TransitionTo(PaymentState.Refunded, timeProvider.GetUtcNow(), "hold_released");
            if (idem is not null) idem.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Failed, payment.UpdatedAt);
        }
        else return PaymentOutcomeHandlingDisposition.AlreadyFinal;
        await payments.SaveChangesAsync(cancellationToken);
        return PaymentOutcomeHandlingDisposition.Applied;
    }

    private async Task<OperationResult<PaymentResult>> FailAndReleaseAsync(Payment payment, IdempotencyRecord idempotency, BillerPaymentResult outcome, CancellationToken ct)
    {
        payment.TransitionTo(PaymentState.Failed, timeProvider.GetUtcNow(), outcome.CustomerMessage ?? outcome.ReasonCode);
        await payments.SaveChangesAsync(ct);
        var released = await wallets.ReleaseHoldAsync(payment.CustomerId, payment.Reference, payment.CustomerId, ct);
        if (released.Succeeded) payment.TransitionTo(PaymentState.Refunded, timeProvider.GetUtcNow(), "hold_released");
        idempotency.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Failed, payment.UpdatedAt);
        await payments.SaveChangesAsync(ct);
        return OperationResult<PaymentResult>.Success(Map(payment));
    }

    private async Task<OperationResult<PaymentResult>> MarkUnknownAsync(Payment payment, IdempotencyRecord idempotency, string? reason, CancellationToken ct)
    {
        payment.TransitionTo(PaymentState.Unknown, timeProvider.GetUtcNow(), reason ?? "outcome_unknown");
        idempotency.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), IdempotencyStatus.Processing, payment.UpdatedAt);
        await payments.SaveChangesAsync(ct);
        return OperationResult<PaymentResult>.Success(Map(payment));
    }

    private async Task<OperationResult<PaymentResult>> RecordFinalAsync(Payment payment, IdempotencyRecord idempotency, IdempotencyStatus status, CancellationToken ct)
    {
        idempotency.RecordResult(JsonSerializer.Serialize(Map(payment), JsonOptions), status, payment.UpdatedAt);
        await payments.SaveChangesAsync(ct);
        return OperationResult<PaymentResult>.Success(Map(payment));
    }

    private static PaymentResult Map(Payment payment) => new(payment.Id, payment.Reference, payment.Status,
        payment.PrincipalAmount, payment.FeeAmount, payment.TotalAmount, payment.Currency,
        payment.BillerTransactionReference, payment.FailureReason, payment.UpdatedAt);

    private static string Fingerprint(Guid customerId, PaymentQuote quote, Guid? agentId)
    {
        var canonical = string.Join('|', customerId, quote.Id, quote.BillerId, quote.ServiceId,
            quote.PrincipalAmount.ToString(System.Globalization.CultureInfo.InvariantCulture), quote.FeeAmount.ToString(System.Globalization.CultureInfo.InvariantCulture), agentId, quote.CustomerInputsJson);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static (DateTimeOffset From, DateTimeOffset To) CairoDay(DateTimeOffset instant)
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time"); }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"); }
        var local = TimeZoneInfo.ConvertTime(instant, zone);
        var day = DateTime.SpecifyKind(local.Date, DateTimeKind.Unspecified);
        var next = day.AddDays(1);
        return (new DateTimeOffset(day, zone.GetUtcOffset(day)), new DateTimeOffset(next, zone.GetUtcOffset(next)));
    }
}
