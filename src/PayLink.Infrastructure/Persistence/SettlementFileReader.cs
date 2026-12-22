using System.Globalization;
using PayLink.Application.Common;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Reconciliation;

namespace PayLink.Infrastructure.Persistence;

/// <summary>Where the mock billers drop their settlement files.</summary>
public sealed record SettlementFileSettings(string Folder);

/// <summary>
/// Reads the mock settlement file {Folder}/{BILLERCODE}-{yyyy-MM-dd}.csv and parses it.
/// Format: a header line "reference,amount,status", then one line per payment, for example PL-0123,350.00,PAID.
/// Blank lines and lines starting with # are ignored.
/// </summary>
public sealed class SettlementFileReader(SettlementFileSettings settings) : ISettlementFileReader
{
    public OperationResult<IReadOnlyList<SettlementRecord>> Parse(string csv)
    {
        if (csv is null)
        {
            return Fail("invalid_settlement_file", "The settlement file is empty.");
        }

        var records = new List<SettlementRecord>();
        var references = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lineNumber = 0;
        foreach (var rawLine in csv.Split('\n'))
        {
            lineNumber++;
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var parts = line.Split(',');
            if (parts.Length != 3)
            {
                return Fail("invalid_settlement_file", $"Line {lineNumber}: expected reference,amount,status.");
            }

            var reference = parts[0].Trim();
            var status = parts[2].Trim();
            if (records.Count == 0 && reference.Equals("reference", StringComparison.OrdinalIgnoreCase) && references.Count == 0)
            {
                continue; // header
            }

            if (reference.Length == 0 || status.Length == 0)
            {
                return Fail("invalid_settlement_file", $"Line {lineNumber}: reference and status are required.");
            }

            if (!decimal.TryParse(parts[1].Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) || amount < 0m || decimal.Round(amount, 2) != amount)
            {
                return Fail("invalid_settlement_file", $"Line {lineNumber}: amount must be a non-negative number with at most two decimals.");
            }

            if (!references.Add(reference))
            {
                return Fail("invalid_settlement_file", $"Line {lineNumber}: reference {reference} appears twice.");
            }

            records.Add(new SettlementRecord(reference, amount, status));
        }

        return OperationResult<IReadOnlyList<SettlementRecord>>.Success(records);
    }

    public async Task<string?> ReadTextAsync(string billerCode, DateOnly businessDate, CancellationToken cancellationToken)
    {
        var code = (billerCode ?? string.Empty).Trim().ToUpperInvariant();
        // The code becomes part of a file name, so only letters, digits, '_' and '-' are allowed.
        if (code.Length == 0 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
        {
            return null;
        }

        var path = Path.Combine(settings.Folder, $"{code}-{businessDate:yyyy-MM-dd}.csv");
        return File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : null;
    }

    private static OperationResult<IReadOnlyList<SettlementRecord>> Fail(string code, string message)
        => OperationResult<IReadOnlyList<SettlementRecord>>.Failure(code, message);
}
