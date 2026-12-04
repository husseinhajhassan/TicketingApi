using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Domain.Entities
{
    public enum ReservationStatus { Held, Confirmed, Expired, Cancelled }

    public class Reservation
    {
        public int Id { get; set; }

        public int EventId { get; set; }
        public Event Event { get; set; } = null!;

        public int SeatId { get; set; }
        public Seat Seat { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public ReservationStatus Status { get; set; } = ReservationStatus.Held;
        public DateTime HeldUntil { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
