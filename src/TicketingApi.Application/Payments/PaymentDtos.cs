using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Payments
{
    public record PayRequest(string PaymentToken);

    public record PaymentDto(
        int PaymentId, int ReservationId, decimal Amount,
        string PaymentStatus, string ReservationStatus);

    public record GatewayResult(bool Succeeded, string Reference);
}
