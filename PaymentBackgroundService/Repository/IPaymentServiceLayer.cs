using PaymentBackgroundService.Entity;
using RabbitMQ.Models;

namespace PaymentBackgroundService.Repository;

public interface IPaymentServiceLayer
{
    Task<Payment> PaymentCreatedAsync(OrderCreatedDto order, CancellationToken token);
    Task EmailFlagUpdate(bool emailSent, Guid orderId, CancellationToken token);
}
