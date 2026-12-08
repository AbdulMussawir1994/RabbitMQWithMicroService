namespace PaymentBackgroundService.Entity;

public sealed class Payment
{
    public int Id { get; set; }

    public Guid OrderId { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime CreateDate { get; set; }

    public bool EmailSent { get; set; }
}