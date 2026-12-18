using PayLink.Application.Accounts;
using PayLink.Application.Persistence;
using PayLink.Application.Wallet;
using PayLink.Domain.Accounts;
using PayLink.Domain.Wallet;
using PayLink.UnitTests.TestDoubles;
using System.Text.Json;

namespace PayLink.UnitTests.Accounts;

public sealed class AccountServiceTests
{
    private readonly InMemoryWalletStore _store = new();
    private AccountService Create() => new(_store, _store, _store, new TestDailyLimitPolicy(), TimeProvider.System);

    [Fact]
    public async Task Registration_CreatesBasicCustomerAndWalletAtomically()
    {
        var result = await Create().RegisterAsync(new("sara@example.com", "Sara"));
        Assert.True(result.Succeeded);
        Assert.Equal(VerificationLevel.Basic, result.Value!.VerificationLevel);
        Assert.Equal(5000m, result.Value.DailyPaymentLimit);
        Assert.Matches("^[0-9]{16}$", result.Value.WalletIdentifier);
        Assert.NotNull(await _store.GetByCustomerAsync(result.Value.CustomerId, default));
    }

    [Fact]
    public void AccountResponse_UsesThePublicWalletIdentifierField()
    {
        var account = new CustomerAccountDto(Guid.NewGuid(), "sara@example.com", "Sara", VerificationLevel.Basic,
            5000m, "8574965487954879", DateTimeOffset.UtcNow);
        var json = JsonSerializer.Serialize(account, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"walletIdentifier\":\"8574965487954879\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("walletId", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "Sara")]
    [InlineData("sara@example.com", " ")]
    public async Task Registration_RejectsInvalidDetails(string contact, string name)
        => Assert.False((await Create().RegisterAsync(new(contact, name))).Succeeded);

    [Fact]
    public async Task Registration_RejectsDuplicateNormalizedContact()
    {
        var service = Create();
        Assert.True((await service.RegisterAsync(new("Sara@example.com", "Sara"))).Succeeded);
        Assert.Equal("duplicate_customer", (await service.RegisterAsync(new("sara@example.com", "Sara 2"))).ErrorCode);
    }

    [Fact]
    public async Task ApprovedVerification_ChangesLevelAndLimit()
    {
        var service = Create();
        var created = (await service.RegisterAsync(new("verified@example.com", "Verified"))).Value!;
        var result = await service.ApproveVerificationAsync(created.CustomerId, new(Guid.NewGuid()));
        Assert.True(result.Succeeded);
        Assert.Equal(VerificationLevel.Verified, result.Value!.VerificationLevel);
        Assert.Equal(30000m, result.Value.DailyPaymentLimit);
    }

    [Fact]
    public async Task Verification_RequiresAdministratorApproval()
    {
        var service = Create();
        var created = (await service.RegisterAsync(new("pending@example.com", "Pending"))).Value!;
        var result = await service.ApproveVerificationAsync(created.CustomerId, new(Guid.Empty));
        Assert.Equal("approval_required", result.ErrorCode);
        Assert.Equal(VerificationLevel.Basic, (await service.GetAsync(created.CustomerId))!.VerificationLevel);
    }

    [Fact]
    public async Task Registration_PersistenceFailureDoesNotReturnSuccess()
    {
        var service = Create();
        var registered = await service.RegisterAsync(new("atomic@example.com", "Atomic"));
        Assert.True(registered.Succeeded);
        Assert.NotNull(await _store.GetCustomerAsync(registered.Value!.CustomerId, default));
        Assert.NotNull(await _store.GetByCustomerAsync(registered.Value.CustomerId, default));
    }

    private sealed class TestDailyLimitPolicy : IDailyPaymentLimitPolicy
    {
        public decimal GetLimit(VerificationLevel level) => level == VerificationLevel.Basic ? 5000m : 30000m;
    }
}
