using System.ComponentModel.DataAnnotations.Schema;

namespace OrderAPI.Entity;

[Table("Order", Schema = "dbo")]
public class Order
{
    public Guid OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; } = 0;
    public string Message { get; set; } = string.Empty;
    public DateTime CreateDate { get; set; } = DateTime.Now;
}

public record OrderRequestDto(string CustomerName, string CustomerEmail, decimal TotalAmount);