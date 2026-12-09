using Microsoft.EntityFrameworkCore;
using OrderAPI.DataContextDb;
using OrderAPI.Entity;
using RabbitMQ.Models;
using RabbitMQ.RabbitMQClient;

namespace OrderAPI.Repository;

public class OrderServiceLayer(OrderDbContext _dbContext, RabbitMQClientService _rabbitMQClientService) : IOrderServiceLayer
{
    public async Task<Order> CreateOrderAsync(OrderRequestDto order, CancellationToken token)
    {
        var newOrder = new Order
        {
            OrderId = Guid.NewGuid(),
            CustomerName = order.CustomerName,
            CustomerEmail = order.CustomerEmail,
            TotalAmount = order.TotalAmount,
            Message = $"Order created successfully - {DateTime.Now}",
            CreateDate = DateTime.Now
        };

        _dbContext.Orders.Add(newOrder);

        if (await _dbContext.SaveChangesAsync(token) > 0)
        {
            await _rabbitMQClientService.PublishAsync(new OrderCreatedDto(newOrder.OrderId, newOrder.CustomerEmail, newOrder.TotalAmount, order.DeliveryStatus), token);
        }
        else
        {
            newOrder.Message = "Order creation failed";
        }

        return newOrder;
    }

    public async Task<Order> GetOrderByIdAsync(Guid orderId, CancellationToken token) =>
        await _dbContext.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == orderId, token)
        ?? new Order { OrderId = orderId, Message = "Order not found", CreateDate = DateTime.Now };
}
