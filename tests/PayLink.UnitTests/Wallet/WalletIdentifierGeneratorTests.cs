using System.Text.RegularExpressions;
using PayLink.Domain.Wallet;

namespace PayLink.UnitTests.Wallet;

public sealed class WalletIdentifierGeneratorTests
{
    [Fact]
    public void Create_ReturnsAnUnpredictableSixteenDigitString()
    {
        var identifiers = Enumerable.Range(0, 100).Select(_ => WalletIdentifierGenerator.Create()).ToArray();

        Assert.All(identifiers, identifier => Assert.Matches(new Regex("^[0-9]{16}$"), identifier));
        Assert.Equal(identifiers.Length, identifiers.Distinct(StringComparer.Ordinal).Count());
    }
}
