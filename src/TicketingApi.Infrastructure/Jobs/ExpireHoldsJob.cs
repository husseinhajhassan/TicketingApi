using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Jobs
{
    public class ExpireHoldsJob
    {
        private readonly AppDbContext _db;

        public ExpireHoldsJob(AppDbContext db) => _db = db;

        public async Task RunAsync()
        {
            var now = DateTime.UtcNow;

            await _db.Reservations
                .Where(r => r.Status == ReservationStatus.Held && r.HeldUntil <= now)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Expired));
        }
    }
}
