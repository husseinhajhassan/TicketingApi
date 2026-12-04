using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Domain.Entities
{
    public enum PaymentStatus { Succeeded, Failed }

    public class Payment
    {
        public int Id { get; set; }

        public int ReservationId { get; set; }
        public Reservation Reservation { get; set; } = null!;

        public decimal Amount { get; set; }
        public PaymentStatus Status { get; set; }
        public string Reference { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
