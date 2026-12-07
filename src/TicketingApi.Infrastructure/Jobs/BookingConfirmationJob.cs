using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Notifications;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Jobs
{
    public class BookingConfirmationJob
    {
        private readonly AppDbContext _db;
        private readonly IEmailSender _email;

        public BookingConfirmationJob(AppDbContext db, IEmailSender email)
        {
            _db = db;
            _email = email;
        }

        public async Task SendAsync(int reservationId)
        {
            var info = await _db.Reservations.AsNoTracking()
                .Where(r => r.Id == reservationId && r.Status == ReservationStatus.Confirmed)
                .Select(r => new
                {
                    r.User.Email,
                    r.User.FullName,
                    EventTitle = r.Event.Title,
                    r.Event.StartsAt,
                    r.Seat.Row,
                    r.Seat.Number
                })
                .FirstOrDefaultAsync();

            if (info is null) return;

            await _email.SendAsync(
                info.Email,
                $"Your booking for {info.EventTitle}",
                $"Hi {info.FullName}, your seat {info.Row}{info.Number} is confirmed for {info.EventTitle} on {info.StartsAt:yyyy-MM-dd HH:mm} UTC.");
        }
    }
}
