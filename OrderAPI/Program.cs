using Microsoft.EntityFrameworkCore;
using OrderAPI.DataContextDb;
using OrderAPI.Repository;
using RabbitMQ.Models;
using RabbitMQ.RabbitMQClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.CommandTimeout(60)));

builder.Services.AddScoped<IOrderServiceLayer, OrderServiceLayer>();

builder.Services.AddSingleton(new RabbitMQClientService(
    builder.Configuration.GetSection("RabbitMq").Get<RabbitMQConfigurations>() ?? new()));

builder.Services.AddSwaggerGen();

var app = builder.Build();

//await using (var scope = app.Services.CreateAsyncScope())
//{
//    await scope.ServiceProvider.GetRequiredService<OrderDbContext>().InitializeDatabaseAsync();
//}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
