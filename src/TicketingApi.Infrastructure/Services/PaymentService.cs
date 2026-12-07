using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Common;
using TicketingApi.Application.Payments;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;
using TicketingApi.Application.Notifications;

namespace TicketingApi.Infrastructure.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _db;
        private readonly IPaymentGateway _gateway;
        private readonly INotificationQueue _notifications;

        public PaymentService(AppDbContext db, IPaymentGateway gateway, INotificationQueue notifications)
        {
            _db = db;
            _gateway = gateway;
            _notifications = notifications;
        }

        public async Task<(ServiceResult Result, PaymentDto? Payment)> PayAsync(
            int reservationId, PayRequest request, int userId)
        {
            var now = DateTime.UtcNow;

            // Filtering by UserId means other people's reservations look like "not found".
            var reservation = await _db.Reservations
                .Include(r => r.Event)
                .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId);
            if (reservation is null) return (ServiceResult.NotFound, null);

            if (reservation.Status == ReservationStatus.Expired)
                return (ServiceResult.Expired, null);

            if (reservation.Status != ReservationStatus.Held)
                return (ServiceResult.Conflict, null);

            if (reservation.HeldUntil <= now)
            {
                reservation.Status = ReservationStatus.Expired;
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateConcurrencyException) { return (ServiceResult.Conflict, null); }
                return (ServiceResult.Expired, null);
            }

            var amount = reservation.Event.TicketPrice;
            var charge = await _gateway.ChargeAsync(amount, request.PaymentToken);

            var payment = new Payment
            {
                Reservation = reservation,
                Amount = amount,
                Status = charge.Succeeded ? PaymentStatus.Succeeded : PaymentStatus.Failed,
                Reference = charge.Reference
            };
            _db.Payments.Add(payment);
            reservation.Status = charge.Succeeded ? ReservationStatus.Confirmed : ReservationStatus.Cancelled;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // The reservation changed under us (double pay, cancel, or expiry).
                return (ServiceResult.Conflict, null);
            }

            if (charge.Succeeded)
                _notifications.QueueBookingConfirmation(reservation.Id);

            var dto = new PaymentDto(payment.Id, reservation.Id, amount,
                payment.Status.ToString(), reservation.Status.ToString());

            return (charge.Succeeded ? ServiceResult.Success : ServiceResult.PaymentFailed, dto);
        }
    }
}
