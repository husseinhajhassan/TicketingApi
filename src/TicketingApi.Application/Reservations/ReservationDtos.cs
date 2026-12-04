using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Reservations
{
    public record CreateReservationRequest(int EventId, int SeatId);

    public record ReservationDto(
        int Id, int EventId, int SeatId, string SeatRow, int SeatNumber,
        string Status, DateTime HeldUntil);
}
