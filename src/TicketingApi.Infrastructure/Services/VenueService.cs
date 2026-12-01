using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Venues;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Services
{
    public class VenueService : IVenueService
    {
        private readonly AppDbContext _db;

        public VenueService(AppDbContext db) => _db = db;

        public async Task<List<VenueDto>> GetAllAsync() =>
            await _db.Venues
                .Select(v => new VenueDto(v.Id, v.Name, v.City))
                .ToListAsync();

        public async Task<VenueDto> CreateAsync(CreateVenueRequest request)
        {
            var venue = new Venue { Name = request.Name, City = request.City };
            _db.Venues.Add(venue);
            await _db.SaveChangesAsync();
            return new VenueDto(venue.Id, venue.Name, venue.City);
        }
    }
}
