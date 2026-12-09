using RabbitMQ.Models;

namespace PaymentBackgroundService.EmailService;

public interface IEmailSender
{
    Task SendAsync(OrderCreatedDto order, CancellationToken token = default);
}
