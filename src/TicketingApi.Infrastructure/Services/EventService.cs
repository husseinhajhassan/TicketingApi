using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Common;
using TicketingApi.Application.Events;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Services
{
    public class EventService : IEventService
    {
        private readonly AppDbContext _db;

        public EventService(AppDbContext db) => _db = db;

        public async Task<PagedResult<EventDto>> GetAsync(EventQuery q)
        {
            var page = Math.Max(q.Page, 1);
            var pageSize = Math.Clamp(q.PageSize, 1, 50);

            var query = _db.Events.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(q.Search))
                query = query.Where(e => e.Title.Contains(q.Search));
            if (q.VenueId.HasValue)
                query = query.Where(e => e.VenueId == q.VenueId.Value);
            if (q.From.HasValue)
                query = query.Where(e => e.StartsAt >= q.From.Value);
            if (q.To.HasValue)
                query = query.Where(e => e.StartsAt <= q.To.Value);

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(e => e.StartsAt).ThenBy(e => e.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EventDto(e.Id, e.Title, e.Description, e.StartsAt,
                    e.TicketPrice, e.VenueId, e.Venue.Name))
                .ToListAsync();

            return new PagedResult<EventDto>(items, page, pageSize, total);
        }

        public async Task<EventDto?> GetByIdAsync(int id) =>
            await _db.Events.AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new EventDto(e.Id, e.Title, e.Description, e.StartsAt,
                    e.TicketPrice, e.VenueId, e.Venue.Name))
                .FirstOrDefaultAsync();

        public async Task<EventDto?> CreateAsync(CreateEventRequest request, int organizerId)
        {
            var venue = await _db.Venues.FindAsync(request.VenueId);
            if (venue is null) return null;

            var ev = new Event
            {
                Title = request.Title,
                Description = request.Description,
                StartsAt = request.StartsAt,
                TicketPrice = request.TicketPrice,
                VenueId = venue.Id,
                OrganizerId = organizerId
            };
            _db.Events.Add(ev);
            await _db.SaveChangesAsync();

            return new EventDto(ev.Id, ev.Title, ev.Description, ev.StartsAt,
                ev.TicketPrice, ev.VenueId, venue.Name);
        }

        public async Task<ServiceResult> UpdateAsync(int id, UpdateEventRequest request, int userId, bool isAdmin)
        {
            var ev = await _db.Events.FindAsync(id);
            if (ev is null) return ServiceResult.NotFound;
            if (!isAdmin && ev.OrganizerId != userId) return ServiceResult.Forbidden;

            ev.Title = request.Title;
            ev.Description = request.Description;
            ev.StartsAt = request.StartsAt;
            ev.TicketPrice = request.TicketPrice;
            await _db.SaveChangesAsync();

            return ServiceResult.Success;
        }

        public async Task<ServiceResult> DeleteAsync(int id, int userId, bool isAdmin)
        {
            var ev = await _db.Events.FindAsync(id);
            if (ev is null) return ServiceResult.NotFound;
            if (!isAdmin && ev.OrganizerId != userId) return ServiceResult.Forbidden;

            _db.Events.Remove(ev);
            await _db.SaveChangesAsync();

            return ServiceResult.Success;
        }
    }
}
