using RabbitMQ.Models;

namespace PaymentBackgroundService.EmailService;

public interface IEmailSender
{
    Task SendAsync(OrderCreatedDto order, bool paymentSucceeded, CancellationToken token = default);
}
