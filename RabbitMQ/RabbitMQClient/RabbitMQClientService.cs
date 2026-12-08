using RabbitMQ.Client;
using RabbitMQ.Models;
using System.Text.Json;

namespace RabbitMQ.RabbitMQClient;

public class RabbitMQClientService(RabbitMQConfigurations configurations) : IAsyncDisposable
{
    public const string QueueName = "order-created-queue";
    public const string FailedQueueName = QueueName + ".failed";
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(10);

    private readonly ConnectionFactory _factory = new()
    {
        HostName = configurations.Host,
        Port = configurations.Port,
        UserName = configurations.Username,
        Password = configurations.Password,
        VirtualHost = configurations.VirtualHost,
        AutomaticRecoveryEnabled = false,
        RequestedConnectionTimeout = ConnectionTimeout,
        RequestedHeartbeat = TimeSpan.FromSeconds(30)
    };

    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private readonly SemaphoreSlim _publishLock = new(1, 1);

    private IConnection? _connection;
    private IChannel? _publisherChannel;
    private bool _queuesDeclared;
    private int _disposed;

    public async Task<IChannel> CreateChannelAsync(bool publisherConfirms, CancellationToken token = default)
    {
        ThrowIfDisposed();
        await _connectionLock.WaitAsync(token);

        try
        {
            ThrowIfDisposed();

            var connection = await GetConnectionAsync(token);

            var channel = await connection.CreateChannelAsync(
                new CreateChannelOptions(publisherConfirmationsEnabled: publisherConfirms, publisherConfirmationTrackingEnabled: publisherConfirms), cancellationToken: token);

            try
            {
                if (!_queuesDeclared)
                {
                    await DeclareQueuesAsync(channel, token);
                    _queuesDeclared = true;
                }

                return channel;
            }
            catch
            {
                await channel.DisposeAsync();
                throw;
            }
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken token)
    {
        if (_connection is { IsOpen: true })
            return _connection;

        var previousConnection = _connection;

        _connection = null;
        _queuesDeclared = false;

        if (previousConnection is not null)
        {
            await previousConnection.DisposeAsync();
        }

        _connection = await _factory.CreateConnectionAsync(token);
        return _connection;
    }

    private static async Task DeclareQueuesAsync(IChannel channel, CancellationToken token)
    {
        await channel.QueueDeclareAsync(queue: FailedQueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: token);

        await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = FailedQueueName
            },
            cancellationToken: token);
    }

    public async Task PublishAsync(OrderCreatedDto message, CancellationToken token = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(message);
        token.ThrowIfCancellationRequested();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);

        timeout.CancelAfter(PublishTimeout);

        var cancellationToken = timeout.Token;
        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = message.OrderId.ToString()
        };

        await _publishLock.WaitAsync(cancellationToken);

        try
        {
            ThrowIfDisposed();

            var channel = await GetPublisherChannelAsync(cancellationToken);

            await channel.BasicPublishAsync(exchange: string.Empty, routingKey: QueueName, mandatory: true, basicProperties: properties, body: body, cancellationToken: cancellationToken);
        }
        catch
        {
            await DisposePublisherChannelAsync();
            throw;
        }
        finally
        {
            _publishLock.Release();
        }
    }

    private async Task<IChannel> GetPublisherChannelAsync(CancellationToken token)
    {
        if (_publisherChannel is { IsOpen: true })
            return _publisherChannel;

        await DisposePublisherChannelAsync();
        _publisherChannel = await CreateChannelAsync(publisherConfirms: true, token: token);
        return _publisherChannel;
    }

    private async ValueTask DisposePublisherChannelAsync()
    {
        var channel = _publisherChannel;

        _publisherChannel = null;

        if (channel is not null)
        {
            await channel.DisposeAsync();
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        await _publishLock.WaitAsync();

        try
        {
            await _connectionLock.WaitAsync();

            try
            {
                try
                {
                    await DisposePublisherChannelAsync();
                }
                finally
                {
                    var connection = _connection;

                    _connection = null;
                    _queuesDeclared = false;

                    if (connection is not null)
                    {
                        await connection.DisposeAsync();
                    }
                }
            }
            finally
            {
                _connectionLock.Release();
            }
        }
        finally
        {
            _publishLock.Release();
        }
        _connectionLock.Dispose();
        _publishLock.Dispose();
    }
}