using Microsoft.AspNetCore.Mvc;
using OrderAPI.Entity;
using OrderAPI.Repository;

namespace OrderAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class OrderController(IOrderServiceLayer orderService) : ControllerBase
{
    [HttpPost("create")]
    public async Task<ActionResult> CreateOrderAsync([FromBody] OrderRequestDto order, CancellationToken token) =>
        Ok(await orderService.CreateOrderAsync(order, token));

    [HttpGet("{orderId}")]
    public async Task<ActionResult> GetOrderByIdAsync(Guid orderId, CancellationToken token) =>
        Ok(await orderService.GetOrderByIdAsync(orderId, token));
}
