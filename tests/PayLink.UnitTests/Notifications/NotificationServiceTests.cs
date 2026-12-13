using PayLink.Application.Integrations;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Domain.Notifications;
using PayLink.Domain.Payments;
using PayLink.UnitTests.TestDoubles;

namespace PayLink.UnitTests.Notifications;

public sealed class NotificationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
    private readonly FakeAccounts _accounts = new();
    private readonly FakeNotificationRepository _repository = new();
    private readonly FakeProvider _sms = new(NotificationChannel.Sms);
    private readonly FakeProvider _email = new(NotificationChannel.Email);
    private readonly FakeProvider _push = new(NotificationChannel.Push);

    private NotificationService Create(int maxAttempts = 3)
        => new(_repository, _accounts, [_sms, _email, _push], new NotificationRetryService(new NotificationRetrySettings(maxAttempts), new FixedTime(Now)), new FixedTime(Now));

    private static PaymentOutcomeEvent Event(Guid customerId, PaymentOutcomeKind kind = PaymentOutcomeKind.Completed, string reference = "PL-1", string? reason = null)
        => new(reference, customerId, kind, 352.50m, reason, Now);

    [Fact]
    public async Task CompletedPayment_SendsSmsAndPushToAPhoneCustomer()
    {
        var customer = _accounts.Add("+201001234567");
        var sent = await Create().NotifyPaymentOutcomeAsync(Event(customer.Id));

        Assert.Equal([NotificationChannel.Sms, NotificationChannel.Push], sent.Select(x => x.Channel).ToArray());
        Assert.All(sent, x => Assert.Equal(NotificationStatus.Sent, x.Status));
        Assert.Contains("352.50", sent[0].Content);
        Assert.Contains("PL-1", sent[0].Content);
        Assert.Equal(customer.ContactIdentifier, _sms.Recipients.Single());
    }

    [Fact]
    public async Task EmailCustomer_GetsEmailAndPushInsteadOfSms()
    {
        var customer = _accounts.Add("sara@example.com");
        var sent = await Create().NotifyPaymentOutcomeAsync(Event(customer.Id));

        Assert.Equal([NotificationChannel.Email, NotificationChannel.Push], sent.Select(x => x.Channel).ToArray());
        Assert.Equal(0, _sms.Calls);
        Assert.Equal(1, _email.Calls);
    }

    [Fact]
    public async Task SmsDown_IsRetriedThreeTimesThenUndelivered_PushStillSent()
    {
        var customer = _accounts.Add("+201001234567");
        _sms.AlwaysFail = true;

        var sent = await Create().NotifyPaymentOutcomeAsync(Event(customer.Id));

        var sms = sent.Single(x => x.Channel == NotificationChannel.Sms);
        Assert.Equal(NotificationStatus.Undelivered, sms.Status);
        Assert.Equal(3, sms.Attempts);
        Assert.Equal(3, _sms.Calls);
        Assert.Equal("down", sms.LastError);
        Assert.Equal(NotificationStatus.Sent, sent.Single(x => x.Channel == NotificationChannel.Push).Status);
    }

    [Fact]
    public async Task ProviderThatRecoversOnTheSecondTry_EndsSentWithTwoAttempts()
    {
        var customer = _accounts.Add("+201001234567");
        _sms.FailFirst = 1;

        var sms = (await Create().NotifyPaymentOutcomeAsync(Event(customer.Id))).Single(x => x.Channel == NotificationChannel.Sms);

        Assert.Equal(NotificationStatus.Sent, sms.Status);
        Assert.Equal(2, sms.Attempts);
    }

    [Fact]
    public async Task ProviderThatThrows_DoesNotEscapeAndEndsUndelivered()
    {
        var customer = _accounts.Add("+201001234567");
        _sms.Throws = true;

        var sent = await Create().NotifyPaymentOutcomeAsync(Event(customer.Id));

        Assert.Equal(NotificationStatus.Undelivered, sent.Single(x => x.Channel == NotificationChannel.Sms).Status);
    }

    [Fact]
    public async Task RequestsAreSavedBeforeDeliveryAndOutcomeIsSavedAfter()
    {
        var customer = _accounts.Add("+201001234567");
        await Create().NotifyPaymentOutcomeAsync(Event(customer.Id));
        Assert.Equal(2, _repository.Saves);
    }

    [Fact]
    public async Task RepeatedEvent_DoesNotSendAgain()
    {
        var customer = _accounts.Add("+201001234567");
        var service = Create();
        await service.NotifyPaymentOutcomeAsync(Event(customer.Id));
        await service.NotifyPaymentOutcomeAsync(Event(customer.Id));

        Assert.Equal(2, _repository.Messages.Count);
        Assert.Equal(1, _sms.Calls);
    }

    [Fact]
    public async Task ProcessingThenCompleted_AreTwoSeparateNotifications()
    {
        var customer = _accounts.Add("+201001234567");
        var service = Create();
        await service.NotifyPaymentOutcomeAsync(Event(customer.Id, PaymentOutcomeKind.Processing));
        await service.NotifyPaymentOutcomeAsync(Event(customer.Id, PaymentOutcomeKind.Completed));

        Assert.Equal(4, _repository.Messages.Count);
    }

    [Fact]
    public async Task UnknownCustomer_SendsNothing()
    {
        var sent = await Create().NotifyPaymentOutcomeAsync(Event(Guid.NewGuid()));
        Assert.Empty(sent);
        Assert.Empty(_repository.Messages);
    }

    [Fact]
    public async Task FailedPayment_TellsTheCustomerTheReasonAndThatTheMoneyIsBack()
    {
        var customer = _accounts.Add("+201001234567");
        var sent = await Create().NotifyPaymentOutcomeAsync(Event(customer.Id, PaymentOutcomeKind.Failed, reason: "Meter not found"));

        Assert.Contains("failed: Meter not found", sent[0].Content);
        Assert.Contains("back in your wallet", sent[0].Content);
    }

    [Fact]
    public void ProcessingText_SaysItIsBeingProcessed()
        => Assert.Contains("being processed", NotificationService.BuildText(Event(Guid.NewGuid(), PaymentOutcomeKind.Processing)));

    [Fact]
    public async Task ListForPayment_ReturnsTheStoredMessages()
    {
        var customer = _accounts.Add("+201001234567");
        var service = Create();
        await service.NotifyPaymentOutcomeAsync(Event(customer.Id));
        Assert.Equal(2, (await service.ListForPaymentAsync("PL-1")).Count);
        Assert.Empty(await service.ListForPaymentAsync("PL-other"));
    }

    [Fact]
    public async Task RetryService_WithoutAProvider_MarksUndelivered()
    {
        var message = new NotificationMessage(Guid.NewGuid(), Guid.NewGuid(), "PL-1", "completed", NotificationChannel.Sms, "+2010", "hi", Now);
        await new NotificationRetryService(new NotificationRetrySettings(), new FixedTime(Now)).DeliverAsync(message, null);
        Assert.Equal(NotificationStatus.Undelivered, message.Status);
        Assert.Equal("no_provider_for_channel", message.LastError);
    }

    [Fact]
    public async Task RetryService_NeverExceedsTheConfiguredAttempts()
    {
        var message = new NotificationMessage(Guid.NewGuid(), Guid.NewGuid(), "PL-1", "completed", NotificationChannel.Sms, "+2010", "hi", Now);
        _sms.AlwaysFail = true;
        await new NotificationRetryService(new NotificationRetrySettings(5), new FixedTime(Now)).DeliverAsync(message, _sms);
        Assert.Equal(5, message.Attempts);
        Assert.Equal(5, _sms.Calls);
    }

    [Fact]
    public void Message_RejectsMissingRecipientOrContent()
    {
        Assert.Throws<ArgumentException>(() => new NotificationMessage(Guid.NewGuid(), Guid.NewGuid(), "PL-1", "completed", NotificationChannel.Sms, " ", "hi", Now));
        Assert.Throws<ArgumentException>(() => new NotificationMessage(Guid.NewGuid(), Guid.NewGuid(), "PL-1", "completed", NotificationChannel.Sms, "+2010", "", Now));
    }

    [Fact]
    public void Message_OnceSentCannotBecomeUndelivered()
    {
        var message = new NotificationMessage(Guid.NewGuid(), Guid.NewGuid(), "PL-1", "completed", NotificationChannel.Sms, "+2010", "hi", Now);
        message.RecordAttempt(true, null, Now);
        message.MarkUndelivered(Now);
        Assert.Equal(NotificationStatus.Sent, message.Status);
    }

    // The payment must be unaffected by anything the notification side does.

    private static PaymentResult Result(PaymentState state, string? reason = null)
        => new(Guid.NewGuid(), "PL-9", state, 350m, 2.5m, 352.5m, "EGP", null, reason, Now);

    [Theory]
    [InlineData(PaymentState.Completed, PaymentOutcomeKind.Completed)]
    [InlineData(PaymentState.Refunded, PaymentOutcomeKind.Failed)]
    [InlineData(PaymentState.Failed, PaymentOutcomeKind.Failed)]
    [InlineData(PaymentState.Unknown, PaymentOutcomeKind.Processing)]
    public async Task PaymentService_PublishesAnEventForEachCustomerRelevantState(PaymentState state, PaymentOutcomeKind expected)
    {
        var publisher = new FakePublisher();
        var service = new EventPublishingPaymentService(new FakePaymentService(Result(state)), publisher, new FixedTime(Now));

        var result = await service.ExecuteAsync(new(Guid.NewGuid(), Guid.NewGuid(), "key-1"));

        Assert.True(result.Succeeded);
        Assert.Equal(expected, publisher.Events.Single().Kind);
        Assert.Equal("PL-9", publisher.Events.Single().PaymentReference);
        Assert.Equal(352.5m, publisher.Events.Single().TotalAmount);
    }

    [Fact]
    public async Task PaymentService_PublishesNothingForARejectedPaymentOrAFailedRequest()
    {
        var publisher = new FakePublisher();
        await new EventPublishingPaymentService(new FakePaymentService(Result(PaymentState.Rejected)), publisher, new FixedTime(Now)).ExecuteAsync(new(Guid.NewGuid(), Guid.NewGuid(), "k"));
        await new EventPublishingPaymentService(new FakePaymentService(null), publisher, new FixedTime(Now)).ExecuteAsync(new(Guid.NewGuid(), Guid.NewGuid(), "k"));
        Assert.Empty(publisher.Events);
    }

    [Fact]
    public async Task BrokenPublisher_DoesNotChangeTheCompletedPaymentResult()
    {
        var publisher = new FakePublisher { Throws = true };
        var service = new EventPublishingPaymentService(new FakePaymentService(Result(PaymentState.Completed)), publisher, new FixedTime(Now));

        var result = await service.ExecuteAsync(new(Guid.NewGuid(), Guid.NewGuid(), "key-1"));

        Assert.True(result.Succeeded);
        Assert.Equal(PaymentState.Completed, result.Value!.Status);
    }

    private static Payment PaymentIn(PaymentState target)
    {
        var payment = new Payment(Guid.NewGuid(), "PL-7", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, 2.5m, "EGP", Now);
        payment.TransitionTo(PaymentState.FundsHeld, Now);
        payment.TransitionTo(PaymentState.SentToBiller, Now);
        payment.TransitionTo(PaymentState.Unknown, Now);
        if (target == PaymentState.Completed) payment.TransitionTo(PaymentState.Completed, Now);
        return payment;
    }

    [Fact]
    public async Task OutcomeHandler_PublishesTheNewStateOnlyWhenTheOutcomeWasApplied()
    {
        var payments = new FakePaymentRepository();
        payments.Payments["PL-7"] = PaymentIn(PaymentState.Completed);
        var inner = new FakeOutcomeHandler();
        var publisher = new FakePublisher();
        var handler = new EventPublishingOutcomeHandler(inner, payments, publisher, new FixedTime(Now));

        await handler.ApplyFinalOutcomeOnceAsync("PL-7", BillerPaymentOutcome.Success, null, default);
        Assert.Equal(PaymentOutcomeKind.Completed, publisher.Events.Single().Kind);

        inner.Disposition = PaymentOutcomeHandlingDisposition.AlreadyFinal;
        await handler.ApplyFinalOutcomeOnceAsync("PL-7", BillerPaymentOutcome.Success, null, default);
        Assert.Single(publisher.Events);
    }

    [Fact]
    public async Task OutcomeHandler_PassesTheDispositionThroughEvenWhenPublishingFails()
    {
        var payments = new FakePaymentRepository();
        payments.Payments["PL-7"] = PaymentIn(PaymentState.Completed);
        var handler = new EventPublishingOutcomeHandler(new FakeOutcomeHandler(), payments, new FakePublisher { Throws = true }, new FixedTime(Now));

        Assert.Equal(PaymentOutcomeHandlingDisposition.Applied, await handler.ApplyFinalOutcomeOnceAsync("PL-7", BillerPaymentOutcome.Success, null, default));
    }
}
