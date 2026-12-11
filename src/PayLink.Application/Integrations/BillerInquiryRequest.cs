namespace PayLink.Application.Integrations;

/// <summary>Protocol-neutral request for retrieving a utility bill before payment.</summary>
/// <param name="ServiceCode">Catalog service code.</param>
/// <param name="CustomerInputs">Customer values keyed by catalog field.</param>
public sealed record BillerInquiryRequest(string ServiceCode, IReadOnlyDictionary<string, string> CustomerInputs);

/// <summary>Standardized bill inquiry response.</summary>
/// <param name="Succeeded">Whether a bill amount was returned.</param>
/// <param name="BillAmount">Exact EGP amount from the biller when successful.</param>
/// <param name="ReasonCode">Stable reason code on failure.</param>
/// <param name="CustomerMessage">Customer-safe explanation on failure.</param>
/// <param name="BillerInquiryReference">Optional biller inquiry reference.</param>
public sealed record BillerInquiryResult(bool Succeeded, decimal? BillAmount = null, string? ReasonCode = null, string? CustomerMessage = null, string? BillerInquiryReference = null);
