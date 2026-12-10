using Microsoft.EntityFrameworkCore;
using PaymentBackgroundService.DataContextDb;
using PaymentBackgroundService.EmailService;
using PaymentBackgroundService.Repository;
using PaymentBackgroundService.Workers;
using RabbitMQ.Models;
using RabbitMQ.RabbitMQClient;

var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContextPool<PaymentDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
    {
        sql.CommandTimeout(60);
        sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
    }), poolSize: 128);

var rabbitMQConfigurations = builder.Configuration.GetRequiredSection("RabbitMQ").Get<RabbitMQConfigurations>()
    ?? throw new InvalidOperationException("RabbitMQ configuration is missing.");

builder.Services.AddSingleton(rabbitMQConfigurations);
builder.Services.AddSingleton<RabbitMQClientService>();
builder.Services.AddHostedService<PaymentWorker>();

builder.Services.AddOptions<EmailOptions>()
    .BindConfiguration(EmailOptions.SectionName)
    .Validate(x => !string.IsNullOrWhiteSpace(x.Host), "SMTP Host is required.")
    .Validate(x => x.Port is > 0 and <= 65535, "Invalid SMTP Port.")
    .Validate(x => !string.IsNullOrWhiteSpace(x.Username), "SMTP Username is required.")
    .Validate(x => !string.IsNullOrWhiteSpace(x.SmtpKey), "SMTP Key is required.")
    .Validate(x => !string.IsNullOrWhiteSpace(x.SenderEmail), "Sender Email is required.")
    .Validate(x => x.TimeoutSeconds is > 0 and <= 300, "Invalid SMTP Timeout.")
    .ValidateOnStart();

builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddScoped<IPaymentServiceLayer, PaymentServiceLayer>();

builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(30));
var host = builder.Build();
//await using (var scope = host.Services.CreateAsyncScope())
//{
//    await scope.ServiceProvider.GetRequiredService<PaymentDbContext>().InitializeDatabaseAsync();
//}
await host.RunAsync();