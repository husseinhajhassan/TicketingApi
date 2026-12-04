using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Seats
{
    public record SeatDto(int Id, string Row, int Number);
    public record GenerateSeatsRequest(int Rows, int SeatsPerRow);
}
