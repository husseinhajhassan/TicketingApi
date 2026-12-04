using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Common;
using TicketingApi.Application.Seats;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Services
{
    public class SeatService : ISeatService
    {
        private readonly AppDbContext _db;

        public SeatService(AppDbContext db) => _db = db;

        public async Task<List<SeatDto>?> GetByVenueAsync(int venueId)
        {
            if (!await _db.Venues.AnyAsync(v => v.Id == venueId))
                return null;

            return await _db.Seats.AsNoTracking()
                .Where(s => s.VenueId == venueId)
                .OrderBy(s => s.Row).ThenBy(s => s.Number)
                .Select(s => new SeatDto(s.Id, s.Row, s.Number))
                .ToListAsync();
        }

        public async Task<(ServiceResult Result, int Count)> GenerateAsync(
            int venueId, GenerateSeatsRequest request)
        {
            if (!await _db.Venues.AnyAsync(v => v.Id == venueId))
                return (ServiceResult.NotFound, 0);

            // Regenerating would duplicate or break seats that reservations will point to later.
            if (await _db.Seats.AnyAsync(s => s.VenueId == venueId))
                return (ServiceResult.Conflict, 0);

            var seats = new List<Seat>();
            for (var r = 0; r < request.Rows; r++)
            {
                var rowName = ((char)('A' + r)).ToString();
                for (var n = 1; n <= request.SeatsPerRow; n++)
                    seats.Add(new Seat { VenueId = venueId, Row = rowName, Number = n });
            }

            _db.Seats.AddRange(seats);
            await _db.SaveChangesAsync();

            return (ServiceResult.Success, seats.Count);
        }
    }
}
