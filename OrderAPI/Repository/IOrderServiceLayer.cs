using OrderAPI.Entity;

namespace OrderAPI.Repository;

public interface IOrderServiceLayer
{
    Task<Order> CreateOrderAsync(OrderRequestDto order, CancellationToken token);
    Task<Order> GetOrderByIdAsync(Guid orderId, CancellationToken token);
}
