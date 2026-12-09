using RabbitMQ.Models;

namespace PaymentBackgroundService.Repository;

public interface IPaymentServiceLayer
{
    Task<bool> PaymentCreatedAsync(OrderCreatedDto order, CancellationToken token);
    Task EmailFlagUpdate(bool emailSent, Guid orderId, CancellationToken token);
}
