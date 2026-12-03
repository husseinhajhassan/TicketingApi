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
        Task<EventDto?> CreateAsync(CreateEventRequest request, int organizerId); // null if the venue doesn't exist
        Task<ServiceResult> UpdateAsync(int id, UpdateEventRequest request, int userId, bool isAdmin);
        Task<ServiceResult> DeleteAsync(int id, int userId, bool isAdmin);
    }
}
