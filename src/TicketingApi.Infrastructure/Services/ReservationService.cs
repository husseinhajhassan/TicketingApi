using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Common;
using TicketingApi.Application.Reservations;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Services
{
    public class ReservationService : IReservationService
    {
        private const int HoldMinutes = 10;
        private readonly AppDbContext _db;

        public ReservationService(AppDbContext db) => _db = db;

        public async Task<(ServiceResult Result, ReservationDto? Reservation)> ReserveAsync(
            CreateReservationRequest request, int userId)
        {
            var now = DateTime.UtcNow;

            var ev = await _db.Events.AsNoTracking()
                .Where(e => e.Id == request.EventId)
                .Select(e => new { e.StartsAt, e.VenueId })
                .FirstOrDefaultAsync();
            if (ev is null) return (ServiceResult.NotFound, null);
            if (ev.StartsAt <= now) return (ServiceResult.Invalid, null);

            // The seat must exist AND belong to this event's venue.
            var seat = await _db.Seats.AsNoTracking()
                .Where(s => s.Id == request.SeatId && s.VenueId == ev.VenueId)
                .Select(s => new { s.Row, s.Number })
                .FirstOrDefaultAsync();
            if (seat is null) return (ServiceResult.NotFound, null);

            // Free the seat if an old hold on it has timed out.
            await _db.Reservations
                .Where(r => r.EventId == request.EventId
                         && r.SeatId == request.SeatId
                         && r.Status == ReservationStatus.Held
                         && r.HeldUntil <= now)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Expired));

            var reservation = new Reservation
            {
                EventId = request.EventId,
                SeatId = request.SeatId,
                UserId = userId,
                Status = ReservationStatus.Held,
                HeldUntil = now.AddMinutes(HoldMinutes)
            };
            _db.Reservations.Add(reservation);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Unique index violation: someone else holds or owns this seat.
                return (ServiceResult.Conflict, null);
            }

            return (ServiceResult.Success, new ReservationDto(
                reservation.Id, reservation.EventId, reservation.SeatId,
                seat.Row, seat.Number, reservation.Status.ToString(), reservation.HeldUntil));
        }

        public async Task<List<ReservationDto>> GetMineAsync(int userId) =>
            await _db.Reservations.AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReservationDto(
                    r.Id, r.EventId, r.SeatId, r.Seat.Row, r.Seat.Number,
                    r.Status.ToString(), r.HeldUntil))
                .ToListAsync();

        public async Task<ServiceResult> CancelAsync(int reservationId, int userId)
        {
            var reservation = await _db.Reservations
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId);
            if (reservation is null) return ServiceResult.NotFound;
            if (reservation.Status != ReservationStatus.Held) return ServiceResult.Conflict;

            reservation.Status = ReservationStatus.Cancelled;
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return ServiceResult.Conflict; }

            return ServiceResult.Success;
        }
    }
}
