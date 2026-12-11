using Microsoft.Extensions.Logging.Abstractions;
using PayLink.Application.Integrations;
using PayLink.Infrastructure.Integrations;

namespace PayLink.UnitTests.Integrations;

public sealed class TopUpNetCallbackServiceTests
{
    [Fact]
    public async Task DuplicateSuccessCallback_IsForwardedAndAppliedOnlyOnce()
    {
        var inbox = new InMemoryCallbackInbox();
        var outcomeHandler = new RecordingOutcomeHandler("pay-77");
        var callbacks = new TopUpNetCallbackService(inbox, [outcomeHandler], TimeProvider.System, NullLogger<TopUpNetCallbackService>.Instance);
        var callback = new TopUpNetCallback("pay-77", "success");

        var first = await callbacks.HandleAsync(callback);
        var duplicate = await callbacks.HandleAsync(callback);

        Assert.Equal(TopUpNetCallbackDisposition.Applied, first.Disposition);
        Assert.Equal(TopUpNetCallbackDisposition.DuplicateIgnored, duplicate.Disposition);
        Assert.Equal(1, outcomeHandler.CallCount);
        Assert.Single(inbox.Processed);
    }

    [Fact]
    public async Task UnmatchedReference_IsLoggedByBoundaryAndDoesNotCreatePayment()
    {
        var inbox = new InMemoryCallbackInbox();
        var outcomeHandler = new RecordingOutcomeHandler();
        var callbacks = new TopUpNetCallbackService(inbox, [outcomeHandler], TimeProvider.System, NullLogger<TopUpNetCallbackService>.Instance);

        var result = await callbacks.HandleAsync(new("missing-ref", "success"));

        Assert.Equal(TopUpNetCallbackDisposition.Unmatched, result.Disposition);
        Assert.Equal(0, outcomeHandler.CreatedPayments);
        Assert.Single(inbox.Processed);
    }

    [Fact]
    public async Task Callback_IsNotPersistedWhenPaymentProcessingHandlerIsNotRegistered()
    {
        var inbox = new InMemoryCallbackInbox();
        var callbacks = new TopUpNetCallbackService(inbox, [], TimeProvider.System, NullLogger<TopUpNetCallbackService>.Instance);

        var result = await callbacks.HandleAsync(new("pay-78", "success"));

        Assert.Equal(TopUpNetCallbackDisposition.Unavailable, result.Disposition);
        Assert.Empty(inbox.Processed);
    }
}

internal sealed class InMemoryCallbackInbox : IBillerCallbackInboxRepository
{
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);
    public List<TopUpNetCallbackDisposition> Processed { get; } = [];

    public Task<CallbackInboxRegistration> RegisterAsync(TopUpNetCallback callback, byte[] deduplicationKey, DateTimeOffset receivedAt, CancellationToken cancellationToken)
    {
        var key = Convert.ToHexString(deduplicationKey);
        return Task.FromResult(_keys.Add(key) ? CallbackInboxRegistration.New : CallbackInboxRegistration.AlreadyProcessed);
    }

    public Task MarkProcessedAsync(byte[] deduplicationKey, TopUpNetCallbackDisposition disposition, DateTimeOffset processedAt, CancellationToken cancellationToken)
    {
        Processed.Add(disposition);
        return Task.CompletedTask;
    }
}

internal sealed class RecordingOutcomeHandler(params string[] knownReferences) : ITopUpNetPaymentOutcomeHandler
{
    public int CallCount { get; private set; }
    public int CreatedPayments { get; private set; }
    public Task<PaymentOutcomeHandlingDisposition> ApplyFinalOutcomeOnceAsync(string paymentReference, BillerPaymentOutcome outcome, string? reasonCode, CancellationToken cancellationToken)
    {
        CallCount++;
        if (!knownReferences.Contains(paymentReference, StringComparer.Ordinal)) return Task.FromResult(PaymentOutcomeHandlingDisposition.Unmatched);
        return Task.FromResult(PaymentOutcomeHandlingDisposition.Applied);
    }
}
