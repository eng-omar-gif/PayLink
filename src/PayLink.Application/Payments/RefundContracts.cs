using PayLink.Application.Common;
using PayLink.Domain.Payments;

namespace PayLink.Application.Payments;

public sealed record RefundRequestDto(Guid RefundId, string PaymentReference, decimal Amount,
    PaymentRefundStatus Status, string? DecisionReason, string? BillerReversalReference,
    DateTimeOffset CreatedAt, DateTimeOffset? ReviewedAt);

public interface IRefundRepository
{
    Task<PaymentRefundRequest?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken);
    Task<PaymentRefundRequest?> GetByIdAsync(Guid refundId, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentRefundRequest>> ListPendingAsync(CancellationToken cancellationToken);
    void Add(PaymentRefundRequest request);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IRefundService
{
    Task<OperationResult<RefundRequestDto>> RequestAsync(Guid customerId, string paymentReference, CancellationToken cancellationToken = default);
    Task<OperationResult<RefundRequestDto>> ApproveAsync(Guid refundId, Guid reviewerId, string billerReversalReference, CancellationToken cancellationToken = default);
    Task<OperationResult<RefundRequestDto>> RejectAsync(Guid refundId, Guid reviewerId, string reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefundRequestDto>> ListPendingAsync(CancellationToken cancellationToken = default);
}
