using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Venues
{
    public interface IVenueService
    {
        Task<List<VenueDto>> GetAllAsync();
        Task<VenueDto> CreateAsync(CreateVenueRequest request);

    }
}
