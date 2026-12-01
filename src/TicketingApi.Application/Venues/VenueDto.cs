using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Venues
{
    public record VenueDto(int Id, string Name, string City);
    public record CreateVenueRequest(string Name, string City);

}
