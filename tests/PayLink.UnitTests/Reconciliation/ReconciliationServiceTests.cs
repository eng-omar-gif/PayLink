using PayLink.Application.Integrations;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Catalog;
using PayLink.Domain.Payments;
using PayLink.Domain.Reconciliation;
using PayLink.Infrastructure.Persistence;
using PayLink.UnitTests.TestDoubles;

namespace PayLink.UnitTests.Reconciliation;

public sealed class ReconciliationServiceTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 12, 10);
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 2, 0, 0, TimeSpan.FromHours(2));
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "paylink-settlement-" + Guid.NewGuid().ToString("N"));
    private readonly FakeBillerCatalog _billers = new();
    private readonly FakeReconciliationRepository _repository = new();
    private readonly FakeOutcomeHandler _outcomes = new();
    private readonly Biller _biller = new(Guid.NewGuid(), "ELECTROCO", "ElectroCo", "JSON", "Immediate", "electroco", 10);

    public ReconciliationServiceTests()
    {
        Directory.CreateDirectory(_folder);
        _billers.Add(_biller);
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private ReconciliationService Create()
        => new(_billers, _repository, new SettlementFileReader(new SettlementFileSettings(_folder)), _outcomes, new FixedTime(Now));

    private void Payment(string reference, PaymentState status, decimal principal = 350m)
        => _repository.Payments.Add(new PaymentSnapshot(Guid.NewGuid(), Guid.NewGuid(), reference, status, principal));

    private static string File(params string[] lines) => "reference,amount,status\n" + string.Join('\n', lines) + "\n";

    private async Task<ReconciliationSummary> Run(string csv)
    {
        var result = await Create().ReconcileTextAsync("electroco", Day, csv);
        Assert.True(result.Succeeded, result.Error);
        return result.Value!;
    }

    [Fact]
    public async Task CompletedPaymentWithMatchingRecord_IsMatched()
    {
        Payment("PL-1", PaymentState.Completed);
        var summary = await Run(File("PL-1,350.00,PAID"));

        Assert.Equal(1, summary.Matched);
        Assert.Equal(0, summary.DifferencesFound);
        Assert.Empty(_repository.Differences);
        Assert.Empty(_outcomes.Calls);
    }

    [Fact]
    public async Task RecordPayLinkDoesNotHave_IsMissingAtPayLink()
    {
        var summary = await Run(File("PL-ghost,120.00,PAID"));

        var difference = Assert.Single(_repository.Differences);
        Assert.Equal(DifferenceKind.MissingAtPayLink, difference.Kind);
        Assert.Equal("PL-ghost", difference.PaymentReference);
        Assert.Equal(120m, difference.SettlementAmount);
        Assert.Equal(1, summary.DifferencesFound);
    }

    [Fact]
    public async Task CompletedPaymentTheBillerDoesNotList_IsMissingAtBiller()
    {
        Payment("PL-1", PaymentState.Completed);
        await Run(File("PL-other,50.00,PAID"));

        Assert.Contains(_repository.Differences, x => x.Kind == DifferenceKind.MissingAtBiller && x.PaymentReference == "PL-1");
    }

    [Fact]
    public async Task DifferentAmount_IsAnAmountMismatch()
    {
        Payment("PL-1", PaymentState.Completed, 350m);
        await Run(File("PL-1,300.00,PAID"));

        var difference = Assert.Single(_repository.Differences);
        Assert.Equal(DifferenceKind.AmountMismatch, difference.Kind);
        Assert.Equal(350m, difference.PayLinkAmount);
        Assert.Equal(300m, difference.SettlementAmount);
    }

    [Theory]
    [InlineData(PaymentState.Failed)]
    [InlineData(PaymentState.Refunded)]
    [InlineData(PaymentState.Rejected)]
    public async Task BillerSaysPaidButPayLinkHasItFailed_IsFlaggedForSupport(PaymentState state)
    {
        Payment("PL-1", state);
        await Run(File("PL-1,350.00,PAID"));

        var difference = Assert.Single(_repository.Differences);
        Assert.Equal(DifferenceKind.StatusMismatch, difference.Kind);
        Assert.Equal(ReviewStatus.Open, difference.ReviewStatus);
        Assert.Equal(state.ToString(), difference.PayLinkStatus);
        Assert.Empty(_outcomes.Calls);
    }

    [Fact]
    public async Task BillerSaysFailedButPayLinkHasItCompleted_IsFlagged()
    {
        Payment("PL-1", PaymentState.Completed);
        await Run(File("PL-1,350.00,FAILED"));
        Assert.Equal(DifferenceKind.StatusMismatch, Assert.Single(_repository.Differences).Kind);
    }

    [Fact]
    public async Task UnknownPaymentListedAsPaid_IsCompleted()
    {
        Payment("PL-1", PaymentState.Unknown);
        var summary = await Run(File("PL-1,350.00,PAID"));

        var call = Assert.Single(_outcomes.Calls);
        Assert.Equal(("PL-1", BillerPaymentOutcome.Success, (string?)null), call);
        Assert.Equal(1, summary.UnknownCompleted);
        Assert.Empty(_repository.Differences);
    }

    [Fact]
    public async Task UnknownPaymentMissingFromANonEmptyFile_IsFailedAndRefunded()
    {
        Payment("PL-1", PaymentState.Unknown);
        var summary = await Run(File("PL-other,50.00,PAID"));

        var call = Assert.Single(_outcomes.Calls);
        Assert.Equal("PL-1", call.Reference);
        Assert.Equal(BillerPaymentOutcome.Failed, call.Outcome);
        Assert.Equal("not_in_settlement_file", call.Reason);
        Assert.Equal(1, summary.UnknownFailedAndRefunded);
    }

    [Fact]
    public async Task UnknownPaymentListedAsFailed_IsFailedAndRefunded()
    {
        Payment("PL-1", PaymentState.Unknown);
        var summary = await Run(File("PL-1,350.00,FAILED"));

        Assert.Equal(BillerPaymentOutcome.Failed, Assert.Single(_outcomes.Calls).Outcome);
        Assert.Equal(1, summary.UnknownFailedAndRefunded);
    }

    [Fact]
    public async Task EmptyFile_IsNotProofThatTheBillerNeverReceivedAnUnknownPayment()
    {
        Payment("PL-1", PaymentState.Unknown);
        await Run(File());

        Assert.Empty(_outcomes.Calls);
        Assert.Equal(DifferenceKind.MissingAtBiller, Assert.Single(_repository.Differences).Kind);
    }

    [Fact]
    public async Task UnknownPaymentWithADifferentAmount_IsFlaggedAndNotAutoCompleted()
    {
        Payment("PL-1", PaymentState.Unknown, 350m);
        await Run(File("PL-1,10.00,PAID"));

        Assert.Empty(_outcomes.Calls);
        Assert.Equal(DifferenceKind.AmountMismatch, Assert.Single(_repository.Differences).Kind);
    }

    [Fact]
    public async Task PaymentTheOutcomeHandlerRefusesToChange_IsNotCounted()
    {
        Payment("PL-1", PaymentState.Unknown);
        _outcomes.Disposition = PaymentOutcomeHandlingDisposition.AlreadyFinal;
        var summary = await Run(File("PL-1,350.00,PAID"));
        Assert.Equal(0, summary.UnknownCompleted);
    }

    [Fact]
    public async Task RunningTwice_DoesNotDuplicateDifferences()
    {
        Payment("PL-1", PaymentState.Completed);
        var csv = File("PL-ghost,10.00,PAID");
        await Run(csv);
        var second = await Run(csv);

        Assert.Equal(2, _repository.Differences.Count);
        Assert.Equal(0, second.DifferencesFound);
    }

    [Fact]
    public async Task MalformedFile_IsRejectedBeforeAnythingChanges()
    {
        Payment("PL-1", PaymentState.Unknown);
        var result = await Create().ReconcileTextAsync("ELECTROCO", Day, File("PL-1,not-a-number,PAID"));

        Assert.False(result.Succeeded);
        Assert.Equal("invalid_settlement_file", result.ErrorCode);
        Assert.Empty(_outcomes.Calls);
        Assert.Empty(_repository.Differences);
    }

    [Fact]
    public async Task UnknownBiller_IsNotFound()
        => Assert.Equal("biller_not_found", (await Create().ReconcileTextAsync("NOPE", Day, File())).ErrorCode);

    [Fact]
    public async Task FromFile_ReadsTheDaysFileFromTheSettlementFolder()
    {
        Payment("PL-1", PaymentState.Completed);
        await System.IO.File.WriteAllTextAsync(Path.Combine(_folder, "ELECTROCO-2026-12-10.csv"), File("PL-1,350.00,PAID"));

        var result = await Create().ReconcileFromFileAsync("electroco", Day);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Value!.Matched);
    }

    [Fact]
    public async Task FromFile_WithNoFile_ReportsItMissing()
        => Assert.Equal("settlement_file_missing", (await Create().ReconcileFromFileAsync("ELECTROCO", Day)).ErrorCode);

    [Fact]
    public async Task DailyRun_CoversEveryActiveBillerAndReportsMissingFiles()
    {
        _billers.Add(new Biller(Guid.NewGuid(), "AQUACO", "AquaCo", "XML", "Immediate", "aquaco", 10));
        await System.IO.File.WriteAllTextAsync(Path.Combine(_folder, "ELECTROCO-2026-12-10.csv"), File());

        var items = await Create().RunDailyAsync(Day);

        Assert.Equal(2, items.Count);
        Assert.True(items.Single(x => x.BillerCode == "ELECTROCO").Result.Succeeded);
        Assert.Equal("settlement_file_missing", items.Single(x => x.BillerCode == "AQUACO").Result.ErrorCode);
    }

    [Fact]
    public async Task Support_CanListByStatusAndMarkADifferenceReviewed()
    {
        await Run(File("PL-ghost,10.00,PAID"));
        var service = Create();
        var difference = (await service.ListDifferencesAsync(ReviewStatus.Open)).Single();

        var reviewer = Guid.NewGuid();
        var reviewed = await service.MarkReviewedAsync(difference.Id, reviewer);

        Assert.True(reviewed.Succeeded);
        Assert.Equal(ReviewStatus.Reviewed, reviewed.Value!.ReviewStatus);
        Assert.Equal(reviewer, reviewed.Value.ReviewedBy);
        Assert.Empty(await service.ListDifferencesAsync(ReviewStatus.Open));
        Assert.Single(await service.ListDifferencesAsync(ReviewStatus.Reviewed));
        Assert.Equal("not_found", (await service.MarkReviewedAsync(Guid.NewGuid(), reviewer)).ErrorCode);
        Assert.Equal("reviewer_required", (await service.MarkReviewedAsync(difference.Id, Guid.Empty)).ErrorCode);
    }

    [Fact]
    public void CairoDay_IsTwentyFourHoursStartingAtMidnightCairoTime()
    {
        var (from, to) = ReconciliationService.CairoDay(Day);
        Assert.Equal(TimeSpan.FromHours(24), to - from);
        Assert.Equal(0, from.Hour);
        Assert.Equal(Day, DateOnly.FromDateTime(from.DateTime));
    }
}

public sealed class SettlementFileReaderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "paylink-reader-" + Guid.NewGuid().ToString("N"));
    private SettlementFileReader Create() => new(new SettlementFileSettings(_folder));

    public SettlementFileReaderTests() => Directory.CreateDirectory(_folder);
    public void Dispose() => Directory.Delete(_folder, true);

    [Fact]
    public void Parse_ReadsRecordsAndSkipsHeaderBlankLinesAndComments()
    {
        var result = Create().Parse("reference,amount,status\r\n\r\n# daily file\r\nPL-1,350.00,PAID\r\nPL-2, 10 ,failed\r\n");

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Value!.Count);
        Assert.True(result.Value[0].IsPaid);
        Assert.Equal(350m, result.Value[0].Amount);
        Assert.True(result.Value[1].IsFailed);
        Assert.Equal(10m, result.Value[1].Amount);
    }

    [Theory]
    [InlineData("PL-1,350.00")]
    [InlineData("PL-1,abc,PAID")]
    [InlineData("PL-1,-5,PAID")]
    [InlineData("PL-1,1.234,PAID")]
    [InlineData(",10,PAID")]
    [InlineData("PL-1,10,PAID\nPL-1,10,PAID")]
    public void Parse_RejectsBadLines(string csv)
    {
        var result = Create().Parse(csv);
        Assert.False(result.Succeeded);
        Assert.Equal("invalid_settlement_file", result.ErrorCode);
    }

    [Fact]
    public void Parse_AnEmptyFileIsValidButHasNoRecords()
        => Assert.Empty(Create().Parse("reference,amount,status\n").Value!);

    [Fact]
    public async Task ReadText_FindsTheFileForTheBillerAndDay()
    {
        await File.WriteAllTextAsync(Path.Combine(_folder, "ELECTROCO-2026-12-10.csv"), "hello");
        Assert.Equal("hello", await Create().ReadTextAsync("electroco", new DateOnly(2026, 12, 10), default));
        Assert.Null(await Create().ReadTextAsync("electroco", new DateOnly(2026, 12, 11), default));
    }

    [Theory]
    [InlineData("../secret")]
    [InlineData("a/b")]
    [InlineData("")]
    public async Task ReadText_RefusesBillerCodesThatCouldEscapeTheFolder(string code)
        => Assert.Null(await Create().ReadTextAsync(code, new DateOnly(2026, 12, 10), default));
}
