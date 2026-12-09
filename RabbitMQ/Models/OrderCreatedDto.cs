namespace RabbitMQ.Models;

public record OrderCreatedDto(Guid OrderId, string CustomerEmail, decimal TotalAmount, bool DeliveryStatus);
