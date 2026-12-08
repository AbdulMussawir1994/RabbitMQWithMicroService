namespace RabbitMQ.Models;

public class EmailOptions
{
    public const string SectionName = "Email";

    public string Host { get; set; } = "smtp-relay.brevo.com";

    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string SmtpKey { get; set; } = string.Empty;

    public string SenderEmail { get; set; } = string.Empty;

    public string SenderName { get; set; } = "PaymentService";

    public int TimeoutSeconds { get; set; } = 15;
}
