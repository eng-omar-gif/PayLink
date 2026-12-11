namespace PayLink.Application.Integrations;

/// <summary>Optional bill inquiry capability for adapters whose biller supports inquiry.</summary>
public interface IBillerInquiryAdapter
{
    /// <summary>Inquires about a bill without holding wallet money.</summary>
    /// <param name="request">Validated biller service and customer inputs.</param>
    /// <param name="cancellationToken">Cancellation requested by the calling operation.</param>
    /// <returns>A bill amount or a normalized inquiry error.</returns>
    Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default);
}
