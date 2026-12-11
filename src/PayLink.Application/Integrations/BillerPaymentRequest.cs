namespace PayLink.Application.Integrations;

/// <summary>Protocol-neutral payment details passed from Payment Processing to a biller adapter.</summary>
/// <param name="ServiceCode">Catalog service code.</param>
/// <param name="PaymentReference">Immutable unique PayLink payment reference.</param>
/// <param name="Amount">Biller principal in EGP; fees are not included.</param>
/// <param name="CustomerInputs">Validated service inputs keyed by the catalog field key.</param>
public sealed record BillerPaymentRequest(string ServiceCode, string PaymentReference, decimal Amount, IReadOnlyDictionary<string, string> CustomerInputs);
