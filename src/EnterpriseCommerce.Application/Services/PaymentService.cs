using EnterpriseCommerce.Application.DTOs.Payments;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IApplicationDbContext _db;
    private readonly IPaymentGateway _gateway;

    public PaymentService(IApplicationDbContext db, IPaymentGateway gateway)
    {
        _db = db;
        _gateway = gateway;
    }

    public async Task<PaymentDto> CreatePaymentAsync(Guid orderId, Guid userId, bool isPrivileged, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (!isPrivileged && order.UserId != userId)
            throw new NotFoundException(nameof(Order), orderId);

        if (order.Status is OrderStatus.Cancelled or OrderStatus.Refunded)
            throw new BadRequestException($"Cannot pay for an order in status '{order.Status}'.");

        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId, cancellationToken);
        if (payment is { Status: PaymentStatus.Successful })
            throw new DuplicateResourceException("This order has already been paid.");

        if (payment is null)
        {
            // Amount and Currency are always the order's server-computed values — never client-supplied.
            payment = new Payment { OrderId = orderId, Amount = order.Total, Currency = order.Currency, Provider = "Fake", Status = PaymentStatus.Pending };
            _db.Payments.Add(payment);
        }

        var result = await _gateway.ChargeAsync(payment.Amount, orderId, cancellationToken);

        // A retry after a prior failure overwrites this same row's outcome rather than creating a
        // second Payment — Payment.OrderId has a unique index (one payment per order).
        payment.Status = result.Succeeded ? PaymentStatus.Successful : PaymentStatus.Failed;
        payment.ProviderReference = result.ProviderReference;
        payment.FailureReason = result.FailureReason;
        payment.ProcessedAt = DateTimeOffset.UtcNow;
        payment.UpdatedAt = DateTimeOffset.UtcNow;

        if (result.Succeeded && order.Status == OrderStatus.Pending)
            order.Confirm();

        await _db.SaveChangesAsync(cancellationToken);

        return MapToDto(payment);
    }

    public async Task<PaymentDto> GetPaymentByIdAsync(Guid paymentId, Guid userId, bool isPrivileged, CancellationToken cancellationToken = default)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Payment), paymentId);

        if (!isPrivileged)
        {
            var order = await _db.Orders.FirstAsync(o => o.Id == payment.OrderId, cancellationToken);
            if (order.UserId != userId)
                throw new NotFoundException(nameof(Payment), paymentId);
        }

        return MapToDto(payment);
    }

    private static PaymentDto MapToDto(Payment payment) => new()
    {
        Id = payment.Id,
        OrderId = payment.OrderId,
        Amount = payment.Amount,
        Currency = payment.Currency,
        Status = payment.Status,
        Provider = payment.Provider,
        ProviderReference = payment.ProviderReference,
        ProcessedAt = payment.ProcessedAt,
        FailureReason = payment.FailureReason,
        CreatedAt = payment.CreatedAt
    };
}
