using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Domain.Entities
{
    public class Event
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartsAt { get; set; }
        public decimal TicketPrice { get; set; }
        public int VenueId { get; set; }
        public Venue Venue { get; set; } = null!;
        public int OrganizerId { get; set; }
        public User Organizer { get; set; } = null!;

    }
}
