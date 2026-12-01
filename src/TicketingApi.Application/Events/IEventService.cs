using System;
using System.Collections.Generic;
using System.Text;
using TicketingApi.Application.Common;

namespace TicketingApi.Application.Events
{
    public interface IEventService
    {
        Task<PagedResult<EventDto>> GetAsync(EventQuery query);
        Task<EventDto?> GetByIdAsync(int id);
        Task<EventDto?> CreateAsync(CreateEventRequest request); // null if the venue doesn't exist
    }

}
