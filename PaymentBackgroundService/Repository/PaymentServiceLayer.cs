using Microsoft.EntityFrameworkCore;
using PaymentBackgroundService.DataContextDb;
using PaymentBackgroundService.Entity;
using RabbitMQ.Models;

namespace PaymentBackgroundService.Repository;

public class PaymentServiceLayer(PaymentDbContext _dbContext) : IPaymentServiceLayer
{
    public async Task EmailFlagUpdate(bool emailSent, Guid orderId, CancellationToken token)
    {
        var payment = await _dbContext.Payments.Where(x => x.OrderId == orderId).FirstOrDefaultAsync(token);

        if (payment is null)
            return;

        payment.EmailSent = emailSent;
        await _dbContext.SaveChangesAsync(token);
    }

    public async Task<Payment> PaymentCreatedAsync(OrderCreatedDto order, CancellationToken token)
    {
        var payment = await _dbContext.Payments.AsNoTracking().Where(x => x.OrderId == order.OrderId).FirstOrDefaultAsync(token);

        if (payment is null)
        {
            payment = new Payment
            {
                OrderId = order.OrderId,
                TotalAmount = order.TotalAmount
            };

            _dbContext.Payments.Add(payment);
            await _dbContext.SaveChangesAsync(token);
        }

        return payment;
    }


}
