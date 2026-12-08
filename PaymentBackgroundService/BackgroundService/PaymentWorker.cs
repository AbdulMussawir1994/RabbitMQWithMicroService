using Microsoft.EntityFrameworkCore;
using PaymentBackgroundService.DataContextDb;
using PaymentBackgroundService.EmailService;
using PaymentBackgroundService.Entity;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Models;
using RabbitMQ.RabbitMQClient;
using System.Text.Json;

namespace PaymentBackgroundService.Workers;

public sealed class PaymentWorker(RabbitMQClientService rabbitMq, IServiceScopeFactory scopes, ILogger<PaymentWorker> logger) : BackgroundService
{
    private const ushort PrefetchCount = 8;
    private static readonly TimeSpan InitialRetryDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retryDelay = InitialRetryDelay;

        logger.LogInformation("Payment worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(onConnected: () => retryDelay = InitialRetryDelay, token: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "RabbitMQ consumer encountered an error.");
            }

            if (stoppingToken.IsCancellationRequested)
                break;

            var delay = retryDelay + TimeSpan.FromMilliseconds(Random.Shared.Next(100, 500));

            logger.LogWarning("Reconnecting to RabbitMQ in {Seconds} seconds.", delay.TotalSeconds);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            retryDelay = TimeSpan.FromSeconds(Math.Min(retryDelay.TotalSeconds * 2, MaxRetryDelay.TotalSeconds));
        }

        logger.LogInformation("Payment worker stopped.");
    }

    private async Task ConsumeAsync(Action onConnected, CancellationToken token)
    {
        await using var channel = await rabbitMq.CreateChannelAsync(publisherConfirms: false, token: token);

        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var consumerCts = CancellationTokenSource.CreateLinkedTokenSource(token);

        var consumerToken = consumerCts.Token;

        channel.ChannelShutdownAsync += (_, args) =>
        {
            logger.LogDebug("RabbitMQ channel closed: {Reason}", args.ReplyText);
            disconnected.TrySetResult();
            return Task.CompletedTask;
        };

        channel.CallbackExceptionAsync += (_, args) =>
        {
            disconnected.TrySetException(args.Exception);
            return Task.CompletedTask;
        };

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: PrefetchCount, global: false, cancellationToken: token);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.UnregisteredAsync += (_, _) =>
        {
            disconnected.TrySetResult();
            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += (_, delivery) => HandleMessageAsync(channel, delivery, consumerToken);

        var consumerTag = await channel.BasicConsumeAsync(queue: RabbitMQClientService.QueueName, autoAck: false, consumer: consumer, cancellationToken: token);

        onConnected();
        logger.LogInformation("Consumer connected. Queue: {Queue}, Prefetch: {Prefetch}", RabbitMQClientService.QueueName, PrefetchCount);

        try
        {
            await disconnected.Task.WaitAsync(token);
        }
        finally
        {
            await consumerCts.CancelAsync();
            await CancelConsumerAsync(channel, consumerTag);
        }
    }

    private async Task HandleMessageAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            var order = DeserializeMessage(delivery.Body.Span);
            await ProcessAsync(order, token);
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
            // Leave the message unacknowledged.
            // RabbitMQ can redeliver it after channel closure.
            return;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process message {MessageId}.", delivery.BasicProperties.MessageId);

            if (!token.IsCancellationRequested && channel.IsOpen)
            {
                await channel.BasicNackAsync(deliveryTag: delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: token);
            }

            return;
        }

        if (!token.IsCancellationRequested && channel.IsOpen)
        {
            await channel.BasicAckAsync(deliveryTag: delivery.DeliveryTag, multiple: false, cancellationToken: token);
        }
    }

    private static OrderCreatedDto DeserializeMessage(ReadOnlySpan<byte> body)
    {
        var order = JsonSerializer.Deserialize<OrderCreatedDto>(body) ?? throw new JsonException("Order message is empty.");

        if (order.OrderId == Guid.Empty)
            throw new JsonException("OrderId cannot be empty.");

        if (string.IsNullOrWhiteSpace(order.CustomerEmail))
            throw new JsonException("CustomerEmail is required.");

        return order;
    }

    private async Task ProcessAsync(OrderCreatedDto order, CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();

        var payment = await db.Payments.FirstOrDefaultAsync(x => x.OrderId == order.OrderId, token);

        if (payment is null)
        {
            payment = new Payment
            {
                OrderId = order.OrderId,
                TotalAmount = order.TotalAmount
            };

            db.Payments.Add(payment);
            await db.SaveChangesAsync(token);
        }

        if (payment.EmailSent)
        {
            logger.LogDebug("Order {OrderId} has already been processed.", order.OrderId);
            return;
        }

        var emailSender = scope.ServiceProvider.GetRequiredService<EmailSender>();

        await emailSender.SendAsync(order, token);
        payment.EmailSent = true;

        await db.SaveChangesAsync(token);

        logger.LogInformation("Payment and email completed for order {OrderId}.", order.OrderId);
    }

    private async Task CancelConsumerAsync(IChannel channel, string consumerTag)
    {
        if (!channel.IsOpen)
            return;

        using var timeout = new CancellationTokenSource(ShutdownTimeout);

        try
        {
            await channel.BasicCancelAsync(consumerTag, cancellationToken: timeout.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to cancel RabbitMQ consumer {ConsumerTag}.", consumerTag);
        }
    }
}