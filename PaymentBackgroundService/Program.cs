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
    .ValidateOnStart();

builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddScoped<IPaymentServiceLayer, PaymentServiceLayer>();

builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(30));

var host = builder.Build();
await host.RunAsync();