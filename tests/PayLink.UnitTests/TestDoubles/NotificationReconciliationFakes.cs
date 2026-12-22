using PayLink.Application.Common;
using PayLink.Application.Catalog;
using PayLink.Application.Integrations;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Application.Persistence;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Accounts;
using PayLink.Domain.Catalog;
using PayLink.Domain.Notifications;
using PayLink.Domain.Payments;
using PayLink.Domain.Reconciliation;

namespace PayLink.UnitTests.TestDoubles;

internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class FakeAccounts : IAccountRepository
{
    public Dictionary<Guid, Customer> Customers { get; } = [];

    public Customer Add(string contact)
    {
        var customer = new Customer(Guid.NewGuid(), contact, "Test Customer", DateTimeOffset.UtcNow);
        Customers[customer.Id] = customer;
        return customer;
    }

    public Task<Customer?> GetCustomerAsync(Guid customerId, CancellationToken cancellationToken) => Task.FromResult(Customers.GetValueOrDefault(customerId));
    public Task<Customer?> GetByContactAsync(string normalizedContact, CancellationToken cancellationToken) => Task.FromResult(Customers.Values.FirstOrDefault(x => x.ContactIdentifier == normalizedContact));
    public Task<IReadOnlyList<Customer>> ListBasicCustomersAsync(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Customer>>(Customers.Values.Where(x => x.VerificationLevel == VerificationLevel.Basic).ToArray());
    public void AddCustomer(Customer customer) => Customers[customer.Id] = customer;
}

internal sealed class FakeNotificationRepository : INotificationRepository
{
    public List<NotificationMessage> Messages { get; } = [];
    public int Saves { get; private set; }

    public Task<bool> ExistsAsync(string paymentReference, string eventKind, CancellationToken cancellationToken)
        => Task.FromResult(Messages.Any(x => x.PaymentReference == paymentReference && x.EventKind == eventKind));
    public Task<IReadOnlyList<NotificationMessage>> ListForPaymentAsync(string paymentReference, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<NotificationMessage>>(Messages.Where(x => x.PaymentReference == paymentReference).ToList());
    public Task<IReadOnlyList<NotificationMessage>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<NotificationMessage>>(Messages.Where(x => x.CustomerId == customerId).ToList());
    public Task<bool> MarkReadAsync(Guid customerId, Guid notificationId, CancellationToken cancellationToken)
        => Task.FromResult(false);
    public Task<int> MarkAllReadAsync(Guid customerId, CancellationToken cancellationToken)
        => Task.FromResult(0);
    public void Add(NotificationMessage message) => Messages.Add(message);
    public Task SaveChangesAsync(CancellationToken cancellationToken) { Saves++; return Task.CompletedTask; }
}

/// <summary>A provider that fails a chosen number of times, always fails, or throws.</summary>
internal sealed class FakeProvider(NotificationChannel channel) : INotificationProvider
{
    public NotificationChannel Channel => channel;
    public int FailFirst { get; set; }
    public bool AlwaysFail { get; set; }
    public bool Throws { get; set; }
    public int Calls { get; private set; }
    public List<string> Recipients { get; } = [];

    public Task<NotificationSendResult> SendAsync(string recipient, string content, CancellationToken cancellationToken)
    {
        Calls++;
        Recipients.Add(recipient);
        if (Throws) throw new InvalidOperationException("provider exploded");
        if (AlwaysFail || Calls <= FailFirst) return Task.FromResult(new NotificationSendResult(false, "down"));
        return Task.FromResult(new NotificationSendResult(true));
    }
}

internal sealed class FakePublisher : IPaymentEventPublisher
{
    public List<PaymentOutcomeEvent> Events { get; } = [];
    public bool Throws { get; set; }

    public void Publish(PaymentOutcomeEvent paymentEvent)
    {
        if (Throws) throw new InvalidOperationException("bus is broken");
        Events.Add(paymentEvent);
    }
}

internal sealed class FakePaymentService(PaymentResult? result) : IPaymentService
{
    public Task<OperationResult<BillInquiryResult>> InquireAsync(BillInquiryRequest request, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<OperationResult<PaymentResult>> ExecuteAsync(ExecutePaymentRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(result is null ? OperationResult<PaymentResult>.Failure("quote_not_found", "no quote") : OperationResult<PaymentResult>.Success(result));

    public Task<OperationResult<PaymentResult>> ApprovePaymentAsync(string paymentReference, Guid administratorId, CancellationToken cancellationToken = default)
        => Task.FromResult(result is null ? OperationResult<PaymentResult>.Failure("payment_not_found", "no payment") : OperationResult<PaymentResult>.Success(result));

    public Task<OperationResult<PaymentResult>> RejectPaymentAsync(string paymentReference, Guid administratorId, string reason, CancellationToken cancellationToken = default)
        => Task.FromResult(result is null ? OperationResult<PaymentResult>.Failure("payment_not_found", "no payment") : OperationResult<PaymentResult>.Success(result));

    public Task<PaymentDetails?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default)
        => Task.FromResult<PaymentDetails?>(null);
}

internal sealed class FakeOutcomeHandler : ITopUpNetPaymentOutcomeHandler
{
    public PaymentOutcomeHandlingDisposition Disposition { get; set; } = PaymentOutcomeHandlingDisposition.Applied;
    public List<(string Reference, BillerPaymentOutcome Outcome, string? Reason)> Calls { get; } = [];

    public Task<PaymentOutcomeHandlingDisposition> ApplyFinalOutcomeOnceAsync(string paymentReference, BillerPaymentOutcome outcome, string? reasonCode, CancellationToken cancellationToken)
    {
        Calls.Add((paymentReference, outcome, reasonCode));
        return Task.FromResult(Disposition);
    }
}

internal sealed class FakePaymentRepository : IPaymentRepository
{
    public Dictionary<string, Payment> Payments { get; } = [];

    public Task<Payment?> GetByReferenceAsync(string reference, CancellationToken cancellationToken) => Task.FromResult(Payments.GetValueOrDefault(reference));
    public Task<Payment?> GetPersistedByReferenceAsync(string reference, CancellationToken cancellationToken) => Task.FromResult(Payments.GetValueOrDefault(reference));
    public Task<IReadOnlyList<AdminPaymentSummary>> ListRecentForAdminAsync(int take, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<AdminPaymentSummary>>([]);
    public Task<IReadOnlyList<PaymentStatusQuery>> ListDueForStatusRequeryAsync(DateTimeOffset at, int take, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<PaymentStatusQuery>>([]);
    public Task<IReadOnlyList<AdminDailyBillerTotals>> GetDailyTotalsAsync(DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<AdminDailyBillerTotals>>([]);
    public Task<PaymentQuote?> GetQuoteAsync(Guid quoteId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task AddQuoteAsync(PaymentQuote quote, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IdempotencyRecord?> GetIdempotencyAsync(Guid customerId, string operation, string key, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<Payment?> GetPaymentAsync(Guid paymentId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task ReloadPaymentAsync(Payment payment, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<decimal> GetDailyPrincipalExposureAsync(Guid customerId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<int> CountDistinctAttemptsSinceAsync(Guid customerId, DateTimeOffset since, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<DateTimeOffset?> GetVelocityBlockExpiryAsync(Guid customerId, DateTimeOffset at, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task AddVelocityBlockAsync(PaymentVelocityBlock block, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task CreatePaymentAsync(Payment payment, IdempotencyRecord idempotency, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class FakeBillerCatalog : IBillerCatalogRepository
{
    public List<Biller> Billers { get; } = [];

    public Task<IReadOnlyList<Biller>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Biller>>(Billers);
    public Task<Biller?> GetByCodeAsync(string code, CancellationToken cancellationToken)
        => Task.FromResult(Billers.FirstOrDefault(x => x.Code == code.Trim().ToUpperInvariant()));
    public void Add(Biller biller) => Billers.Add(biller);
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class FakeReconciliationRepository : IReconciliationRepository
{
    public List<PaymentSnapshot> Payments { get; } = [];
    public List<ReconciliationDifference> Differences { get; } = [];

    public Task<IReadOnlyList<PaymentSnapshot>> ListPaymentsAsync(Guid billerId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<PaymentSnapshot>>(Payments.ToList());
    public Task<IReadOnlyList<PaymentSnapshot>> FindPaymentsAsync(Guid billerId, IReadOnlyCollection<string> references, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<PaymentSnapshot>>([]);
    public Task<bool> DifferenceExistsAsync(Guid billerId, DateOnly businessDate, DifferenceKind kind, string paymentReference, CancellationToken cancellationToken)
        => Task.FromResult(Differences.Any(x => x.BillerId == billerId && x.BusinessDate == businessDate && x.Kind == kind && x.PaymentReference == paymentReference));
    public void AddDifference(ReconciliationDifference difference) => Differences.Add(difference);
    public Task<ReconciliationDifference?> GetDifferenceAsync(Guid differenceId, CancellationToken cancellationToken)
        => Task.FromResult(Differences.FirstOrDefault(x => x.Id == differenceId));
    public Task<IReadOnlyList<ReconciliationDifference>> ListDifferencesAsync(ReviewStatus? status, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<ReconciliationDifference>>(Differences.Where(x => status == null || x.ReviewStatus == status).ToList());
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
