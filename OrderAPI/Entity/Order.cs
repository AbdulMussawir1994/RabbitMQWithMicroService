namespace OrderAPI.Entity;

public class Order
{
    public Guid OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; } = 0;
    public string Message { get; set; } = string.Empty;
    public DateTime CreateDate { get; set; } = DateTime.Now;
}

public record OrderRequestDto(string CustomerName, string CustomerEmail, decimal TotalAmount, bool DeliveryStatus);