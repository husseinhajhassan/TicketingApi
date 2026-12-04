using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Payments
{
    public interface IPaymentGateway
    {
        Task<GatewayResult> ChargeAsync(decimal amount, string paymentToken);
    }
}
