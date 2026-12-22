using PayLink.Application.Catalog;
using PayLink.Application.Common;
using PayLink.Application.Integrations;
using PayLink.Domain.Payments;
using PayLink.Domain.Reconciliation;

namespace PayLink.Application.Reconciliation;

/// <summary>
/// Compares a biller's settlement records with PayLink's payments of the same day.
/// An Unknown payment is decided here only when the file gives proof: PAID completes it, FAILED or absence from a non-empty file fails and refunds it.
/// Every other disagreement becomes a difference for support to review.
/// </summary>
public sealed class ReconciliationService(
    IBillerCatalogRepository billers,
    IReconciliationRepository reconciliation,
    ISettlementFileReader fileReader,
    ITopUpNetPaymentOutcomeHandler outcomes,
    TimeProvider timeProvider) : IReconciliationService
{
    public async Task<OperationResult<ReconciliationSummary>> ReconcileFromFileAsync(string billerCode, DateOnly businessDate, CancellationToken cancellationToken = default)
    {
        var text = await fileReader.ReadTextAsync(billerCode, businessDate, cancellationToken);
        return text is null
            ? OperationResult<ReconciliationSummary>.Failure("settlement_file_missing", $"No settlement file found for {billerCode.Trim().ToUpperInvariant()} on {businessDate:yyyy-MM-dd}.")
            : await ReconcileTextAsync(billerCode, businessDate, text, cancellationToken);
    }

    public async Task<OperationResult<ReconciliationSummary>> ReconcileTextAsync(string billerCode, DateOnly businessDate, string csv, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(billerCode))
        {
            return OperationResult<ReconciliationSummary>.Failure("invalid_request", "A biller code is required.");
        }

        var biller = await billers.GetByCodeAsync(billerCode, cancellationToken);
        if (biller is null)
        {
            return OperationResult<ReconciliationSummary>.Failure("biller_not_found", "Biller was not found.");
        }

        var parsed = fileReader.Parse(csv);
        if (!parsed.Succeeded)
        {
            return OperationResult<ReconciliationSummary>.Failure(parsed.ErrorCode!, parsed.Error!);
        }

        var records = parsed.Value!.ToDictionary(x => x.PaymentReference, StringComparer.OrdinalIgnoreCase);
        var (from, to) = CairoDay(businessDate);
        var payments = (await reconciliation.ListPaymentsAsync(biller.Id, from, to, cancellationToken)).ToList();

        // A record may belong to a payment created on another day. Look those up so they are compared, not reported as unknown to PayLink.
        var known = payments.Select(x => x.Reference).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var extraReferences = records.Keys.Where(x => !known.Contains(x)).ToArray();
        if (extraReferences.Length > 0)
        {
            payments.AddRange(await reconciliation.FindPaymentsAsync(biller.Id, extraReferences, cancellationToken));
        }

        var fileHasRecords = records.Count > 0;
        var matched = 0;
        var differences = 0;
        var unknownCompleted = 0;
        var unknownFailed = 0;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        async Task<bool> FlagAsync(DifferenceKind kind, PaymentSnapshot? payment, string reference, SettlementRecord? record, string detail)
        {
            if (await reconciliation.DifferenceExistsAsync(biller.Id, businessDate, kind, reference, cancellationToken))
            {
                return false;
            }

            reconciliation.AddDifference(new ReconciliationDifference(Guid.NewGuid(), biller.Id, biller.Code, businessDate, kind, reference,
                payment?.Id, payment?.Status.ToString(), payment?.PrincipalAmount, record?.Status, record?.Amount, detail, timeProvider.GetUtcNow()));
            return true;
        }

        foreach (var payment in payments)
        {
            if (!seen.Add(payment.Reference))
            {
                continue;
            }

            records.TryGetValue(payment.Reference, out var record);
            var open = payment.Status is PaymentState.Unknown or PaymentState.SentToBiller;

            if (record is null)
            {
                if (payment.Status == PaymentState.Unknown && fileHasRecords)
                {
                    // A complete file without the payment is proof the biller never received it.
                    if (await outcomes.ApplyFinalOutcomeOnceAsync(payment.Reference, BillerPaymentOutcome.Failed, "not_in_settlement_file", cancellationToken) == PaymentOutcomeHandlingDisposition.Applied)
                    {
                        unknownFailed++;
                    }

                    matched++;
                }
                else if (payment.Status == PaymentState.Unknown)
                {
                    if (await FlagAsync(DifferenceKind.MissingAtBiller, payment, payment.Reference, null, "Settlement file has no records, so the Unknown payment was left for review."))
                    {
                        differences++;
                    }
                }
                else if (payment.Status == PaymentState.Completed)
                {
                    if (await FlagAsync(DifferenceKind.MissingAtBiller, payment, payment.Reference, null, "PayLink shows this payment as Completed but the biller's settlement file does not list it."))
                    {
                        differences++;
                    }
                }
                else
                {
                    matched++;
                }

                continue;
            }

            if (record.IsPaid || record.IsFailed)
            {
                if (record.IsPaid && record.Amount != payment.PrincipalAmount)
                {
                    if (await FlagAsync(DifferenceKind.AmountMismatch, payment, payment.Reference, record,
                            $"PayLink amount {payment.PrincipalAmount:0.00} differs from settlement amount {record.Amount:0.00}."))
                    {
                        differences++;
                    }

                    continue;
                }

                if (open)
                {
                    var outcome = record.IsPaid ? BillerPaymentOutcome.Success : BillerPaymentOutcome.Failed;
                    if (await outcomes.ApplyFinalOutcomeOnceAsync(payment.Reference, outcome, record.IsPaid ? null : "biller_reported_failed", cancellationToken) == PaymentOutcomeHandlingDisposition.Applied)
                    {
                        if (record.IsPaid)
                        {
                            unknownCompleted++;
                        }
                        else
                        {
                            unknownFailed++;
                        }
                    }

                    matched++;
                    continue;
                }

                var agrees = record.IsPaid
                    ? payment.Status == PaymentState.Completed
                    : payment.Status is PaymentState.Failed or PaymentState.Refunded or PaymentState.Rejected;
                if (agrees)
                {
                    matched++;
                }
                else if (await FlagAsync(DifferenceKind.StatusMismatch, payment, payment.Reference, record,
                             $"PayLink status is {payment.Status} but the biller settled it as {record.Status.ToUpperInvariant()}."))
                {
                    differences++;
                }

                continue;
            }

            if (await FlagAsync(DifferenceKind.StatusMismatch, payment, payment.Reference, record,
                    $"Settlement status '{record.Status}' is not PAID or FAILED; PayLink status is {payment.Status}."))
            {
                differences++;
            }
        }

        foreach (var record in records.Values.Where(x => !seen.Contains(x.PaymentReference)))
        {
            if (await FlagAsync(DifferenceKind.MissingAtPayLink, null, record.PaymentReference, record,
                    "The biller's settlement file lists a payment that PayLink does not have."))
            {
                differences++;
            }
        }

        await reconciliation.SaveChangesAsync(cancellationToken);
        return OperationResult<ReconciliationSummary>.Success(new(biller.Code, businessDate, records.Count, seen.Count, matched, differences, unknownCompleted, unknownFailed));
    }

    public async Task<IReadOnlyList<ReconciliationRunItem>> RunDailyAsync(DateOnly businessDate, CancellationToken cancellationToken = default)
    {
        var items = new List<ReconciliationRunItem>();
        foreach (var biller in (await billers.ListAsync(cancellationToken)).Where(x => x.IsActive))
        {
            try
            {
                items.Add(new(biller.Code, await ReconcileFromFileAsync(biller.Code, businessDate, cancellationToken)));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                items.Add(new(biller.Code, OperationResult<ReconciliationSummary>.Failure("reconciliation_error", exception.Message)));
            }
        }

        return items;
    }

    public Task<IReadOnlyList<ReconciliationDifference>> ListDifferencesAsync(ReviewStatus? status, CancellationToken cancellationToken = default)
        => reconciliation.ListDifferencesAsync(status, cancellationToken);

    public async Task<OperationResult<ReconciliationDifference>> MarkReviewedAsync(Guid differenceId, Guid reviewerId, CancellationToken cancellationToken = default)
    {
        if (reviewerId == Guid.Empty)
        {
            return OperationResult<ReconciliationDifference>.Failure("reviewer_required", "A reviewer is required.");
        }

        var difference = await reconciliation.GetDifferenceAsync(differenceId, cancellationToken);
        if (difference is null)
        {
            return OperationResult<ReconciliationDifference>.Failure("not_found", "Difference was not found.");
        }

        difference.MarkReviewed(reviewerId, timeProvider.GetUtcNow());
        await reconciliation.SaveChangesAsync(cancellationToken);
        return OperationResult<ReconciliationDifference>.Success(difference);
    }

    /// <summary>The Cairo calendar date of an instant.</summary>
    public static DateOnly CairoDate(DateTimeOffset instant)
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
    }

    /// <summary>The Cairo business day as a UTC range, the same day boundary the payment module uses for daily limits.</summary>
    public static (DateTimeOffset From, DateTimeOffset To) CairoDay(DateOnly businessDate)
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        }
        var start = businessDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var next = start.AddDays(1);
        return (new DateTimeOffset(start, zone.GetUtcOffset(start)), new DateTimeOffset(next, zone.GetUtcOffset(next)));
    }
}
