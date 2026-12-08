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
        var saveOrder = await _dbContext.SaveChangesAsync(token) > 0;

        if (saveOrder)
        {
            await _rabbitMQClientService.PublishAsync(new OrderCreatedDto(newOrder.OrderId, newOrder.CustomerEmail, newOrder.TotalAmount), token);
        }
        else
        {
            newOrder.Message = "Order creation failed";
        }

        return newOrder;
    }

    public async Task<Order> GetOrderByIdAsync(Guid orderId, CancellationToken token)
    {
        var order = await _dbContext.Orders.AsNoTracking().Where(x => x.OrderId == orderId).FirstOrDefaultAsync(token);

        if (order is null)
        {
            return new Order
            {
                OrderId = orderId,
                CustomerName = string.Empty,
                CustomerEmail = string.Empty,
                TotalAmount = 0,
                Message = "Order not found",
                CreateDate = DateTime.UtcNow
            };
        }

        return order;
    }
}
