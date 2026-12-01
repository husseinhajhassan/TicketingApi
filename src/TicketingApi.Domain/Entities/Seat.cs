using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Domain.Entities
{
    public class Seat
    {
        public int Id { get; set; }
        public string Row { get; set; } = string.Empty;
        public int Number { get; set; }

        public int VenueId { get; set; }
        public Venue Venue { get; set; } = null!;
    }
}
