using System.Security.Cryptography;

namespace PayLink.Domain.Wallet;

/// <summary>Creates unpredictable public wallet identifiers without changing internal wallet keys.</summary>
public static class WalletIdentifierGenerator
{
    public static string Create()
    {
        Span<char> digits = stackalloc char[16];
        for (var index = 0; index < digits.Length; index++)
        {
            digits[index] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        return new string(digits);
    }
}
