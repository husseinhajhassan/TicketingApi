using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Events
{
    public record EventDto(
    int Id, string Title, string? Description,
    DateTime StartsAt, decimal TicketPrice, int VenueId, string VenueName);

    public record CreateEventRequest(
        string Title, string? Description,
        DateTime StartsAt, decimal TicketPrice, int VenueId);

    public record EventQuery(
        string? Search, int? VenueId, DateTime? From, DateTime? To,
        int Page = 1, int PageSize = 10);

    public record UpdateEventRequest(
    string Title, string? Description, DateTime StartsAt, decimal TicketPrice);
}
