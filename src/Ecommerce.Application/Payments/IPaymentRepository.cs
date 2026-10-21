using Ecommerce.Domain.Entities.Transactions;
using PaymentEntity = Ecommerce.Domain.Entities.Transactions.Payments;

namespace Ecommerce.Application.Repositories;

public interface IPaymentRepository
{
    Task<Orders?> FindOrderWithDetailsAsync(Guid orderId, CancellationToken ct = default);
    Task<PaymentEntity?> FindPaymentByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentEntity>> GetPaymentsByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task AddPaymentAsync(PaymentEntity payment, CancellationToken ct = default);
    Task<bool> TryRestoreStockAsync(Guid productId, int quantity, CancellationToken ct = default);
}
