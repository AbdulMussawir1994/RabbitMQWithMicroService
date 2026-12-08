using Microsoft.AspNetCore.Mvc;
using OrderAPI.Entity;
using OrderAPI.Repository;

namespace OrderAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderController(IOrderServiceLayer _orderServiceLayer) : ControllerBase
    {
        [HttpPost("create")]
        public async Task<ActionResult> CreateOrderAsync([FromBody] OrderRequestDto order, CancellationToken token)
        {
            var createdOrder = await _orderServiceLayer.CreateOrderAsync(order, token);
            return Ok(createdOrder);
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult> GetOrderByIdAsync(Guid orderId, CancellationToken token)
        {
            var order = await _orderServiceLayer.GetOrderByIdAsync(orderId, token);
            return Ok(order);
        }
    }
}
