using PayLink.Application.Common;
using PayLink.Domain.Payments;
using PayLink.Domain.Reconciliation;

namespace PayLink.Application.Reconciliation;

/// <summary>What one reconciliation run found for one biller and one day.</summary>
public sealed record ReconciliationSummary(string BillerCode, DateOnly BusinessDate, int SettlementRecords, int PaymentsChecked,
    int Matched, int DifferencesFound, int UnknownCompleted, int UnknownFailedAndRefunded);

/// <summary>The result of one biller in a daily run (some billers may have no file yet).</summary>
public sealed record ReconciliationRunItem(string BillerCode, OperationResult<ReconciliationSummary> Result);

/// <summary>Reconciliation operations: compare settlement files with PayLink payments and report the differences.</summary>
public interface IReconciliationService
{
    /// <summary>Reconciles settlement-file text (CSV) that support uploaded.</summary>
    Task<OperationResult<ReconciliationSummary>> ReconcileTextAsync(string billerCode, DateOnly businessDate, string csv, CancellationToken cancellationToken = default);

    /// <summary>Reads the biller's file for the day from the settlement folder and reconciles it.</summary>
    Task<OperationResult<ReconciliationSummary>> ReconcileFromFileAsync(string billerCode, DateOnly businessDate, CancellationToken cancellationToken = default);

    /// <summary>The nightly job: every active biller for one day.</summary>
    Task<IReadOnlyList<ReconciliationRunItem>> RunDailyAsync(DateOnly businessDate, CancellationToken cancellationToken = default);

    /// <summary>The report for support.</summary>
    Task<IReadOnlyList<ReconciliationDifference>> ListDifferencesAsync(ReviewStatus? status, CancellationToken cancellationToken = default);

    Task<OperationResult<ReconciliationDifference>> MarkReviewedAsync(Guid differenceId, Guid reviewerId, CancellationToken cancellationToken = default);
}

/// <summary>Reads and parses biller settlement files (CSV: reference,amount,status).</summary>
public interface ISettlementFileReader
{
    /// <summary>Parses CSV text. A bad line gives a clear failure, never a partial file.</summary>
    OperationResult<IReadOnlyList<SettlementRecord>> Parse(string csv);

    /// <summary>Returns the text of the biller's file for the day, or null when it has not arrived.</summary>
    Task<string?> ReadTextAsync(string billerCode, DateOnly businessDate, CancellationToken cancellationToken);
}

/// <summary>A payment as reconciliation needs it, without the wallet and history details.</summary>
public sealed record PaymentSnapshot(Guid Id, Guid CustomerId, string Reference, PaymentState Status, decimal PrincipalAmount);

/// <summary>Persistence for reconciliation. Payment data is read only; payment state changes go through the payment module.</summary>
public interface IReconciliationRepository
{
    Task<IReadOnlyList<PaymentSnapshot>> ListPaymentsAsync(Guid billerId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentSnapshot>> FindPaymentsAsync(Guid billerId, IReadOnlyCollection<string> references, CancellationToken cancellationToken);
    Task<bool> DifferenceExistsAsync(Guid billerId, DateOnly businessDate, DifferenceKind kind, string paymentReference, CancellationToken cancellationToken);
    void AddDifference(ReconciliationDifference difference);
    Task<ReconciliationDifference?> GetDifferenceAsync(Guid differenceId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReconciliationDifference>> ListDifferencesAsync(ReviewStatus? status, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
