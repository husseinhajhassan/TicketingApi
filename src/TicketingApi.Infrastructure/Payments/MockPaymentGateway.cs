using System;
using System.Collections.Generic;
using System.Text;
using TicketingApi.Application.Payments;

namespace TicketingApi.Infrastructure.Payments
{
    public class MockPaymentGateway : IPaymentGateway
    {
        public Task<GatewayResult> ChargeAsync(decimal amount, string paymentToken)
        {
            var succeeded = paymentToken == "tok_success";
            return Task.FromResult(new GatewayResult(succeeded, $"mock_{Guid.NewGuid():N}"));
        }
    }
}
