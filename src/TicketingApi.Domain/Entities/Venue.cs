using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Domain.Entities
{
    public class Venue
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;

        public List<Seat> Seats { get; set; } = new();
        public List<Event> Events { get; set; } = new();
    }
}
