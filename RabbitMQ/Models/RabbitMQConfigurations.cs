namespace RabbitMQ.Models;


public class RabbitMQConfigurations
{
    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string Username { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public string ExchangeName { get; init; } = default!;
    public string QueueName { get; init; } = default!;
    public string RoutingKey { get; init; } = default!;
    public ushort PrefetchCount { get; init; } = 10;
    public string VirtualHost { get; init; } = "/";
}