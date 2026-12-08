using Microsoft.EntityFrameworkCore;
using OrderAPI.DataContextDb;
using OrderAPI.Repository;
using RabbitMQ.Models;
using RabbitMQ.RabbitMQClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

builder.Services.AddDbContext<OrderDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        SqlOptions =>
        {
            SqlOptions.CommandTimeout((int)TimeSpan.FromMinutes(1).TotalSeconds);
        });
});

builder.Services.AddScoped<IOrderServiceLayer, OrderServiceLayer>();

builder.Services.AddSingleton(new RabbitMQClientService(
    builder.Configuration.GetSection("RabbitMq").Get<RabbitMQConfigurations>() ?? new()));


builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
