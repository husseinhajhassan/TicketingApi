using System;
using System.Collections.Generic;
using System.Text;
using TicketingApi.Application.Common;

namespace TicketingApi.Application.Seats
{
    public interface ISeatService
    {
        Task<List<SeatDto>?> GetByVenueAsync(int venueId); // null if the venue doesn't exist
        Task<(ServiceResult Result, int Count)> GenerateAsync(int venueId, GenerateSeatsRequest request);
    }
}
