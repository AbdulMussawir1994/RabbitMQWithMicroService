using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using RabbitMQ.Models;

namespace PaymentBackgroundService.EmailService;

public class EmailSender(IOptions<EmailOptions> options, ILogger<EmailSender> logger) : IAsyncDisposable
{
    private readonly EmailOptions _options = options.Value;
    private readonly SemaphoreSlim _smtpLock = new(1, 1);
    private SmtpClient? _smtpClient;
    private bool _disposed;

    public async Task SendAsync(OrderCreatedDto order, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        token.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(order.CustomerEmail))
            throw new ArgumentException("Customer email is required.", nameof(order));

        using var message = CreateMessage(order);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);

        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        var cancellationToken = timeoutCts.Token;

        await _smtpLock.WaitAsync(cancellationToken);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var client = await GetConnectedClientAsync(cancellationToken);

            await client.SendAsync(message, cancellationToken);

            logger.LogInformation("Email accepted by Brevo for order {OrderId}.", order.OrderId);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            ResetConnection();
            throw;
        }
        catch (Exception ex)
        {
            ResetConnection();
            logger.LogError(ex, "SMTP email request failed for order {OrderId}.", order.OrderId);
            throw;
        }
        finally
        {
            _smtpLock.Release();
        }
    }

    private MimeMessage CreateMessage(OrderCreatedDto order)
    {
        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(_options.SenderName, _options.SenderEmail));
        message.To.Add(MailboxAddress.Parse(order.CustomerEmail.Trim()));
        message.Subject = $"Payment received for order {order.OrderId}";
        message.Body = new TextPart("plain")
        {
            Text = FormattableString.Invariant($"Payment of {order.TotalAmount:0.00} was recorded for your order {order.OrderId}.")
        };
        return message;
    }

    private async Task<SmtpClient> GetConnectedClientAsync(CancellationToken token)
    {
        if (_smtpClient is { IsConnected: true, IsAuthenticated: true })
        {
            return _smtpClient;
        }

        ResetConnection();
        _smtpClient = new SmtpClient
        {
            Timeout = checked(_options.TimeoutSeconds * 1000)
        };

        await _smtpClient.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.StartTls, token);
        await _smtpClient.AuthenticateAsync(_options.Username, _options.SmtpKey, token);
        logger.LogInformation("Connected and authenticated with Brevo SMTP.");
        return _smtpClient;
    }

    private void ResetConnection()
    {
        _smtpClient?.Dispose();
        _smtpClient = null;
    }

    public async ValueTask DisposeAsync()
    {
        await _smtpLock.WaitAsync();

        try
        {
            if (_disposed)
                return;

            _disposed = true;

            if (_smtpClient is { IsConnected: true })
            {
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

                try
                {
                    await _smtpClient.DisconnectAsync(quit: true, cancellationToken: timeoutCts.Token);
                }
                catch (Exception ex)
                {
                    logger.LogDebug(ex, "SMTP graceful disconnect failed.");
                }
            }
        }
        finally
        {
            ResetConnection();
            _smtpLock.Release();
        }
    }
}