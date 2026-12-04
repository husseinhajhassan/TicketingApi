using System;
using System.Collections.Generic;
using System.Text;
using TicketingApi.Application.Common;

namespace TicketingApi.Application.Payments
{
    public interface IPaymentService
    {
        Task<(ServiceResult Result, PaymentDto? Payment)> PayAsync(
            int reservationId, PayRequest request, int userId);
    }
}
