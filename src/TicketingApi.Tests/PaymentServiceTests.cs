using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Moq;
using TicketingApi.Application.Common;
using TicketingApi.Application.Notifications;
using TicketingApi.Application.Payments;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;
using TicketingApi.Infrastructure.Services;
using Xunit;

namespace TicketingApi.Tests
{
    internal static class PaymentTestDb
    {
        private const string ConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=TicketingDb_PaymentTests;Trusted_Connection=True;TrustServerCertificate=True;";

        private static readonly SemaphoreSlim Lock = new(1, 1);
        private static bool _ready;

        public static AppDbContext Create() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

        // Builds the database from the real migrations once per test run.
        public static async Task EnsureReadyAsync()
        {
            await Lock.WaitAsync();
            try
            {
                if (_ready) return;
                await using var db = Create();
                await db.Database.EnsureDeletedAsync();
                await db.Database.MigrateAsync();
                _ready = true;
            }
            finally
            {
                Lock.Release();
            }
        }
    }

    public class PaymentServiceTests
    {
        private const decimal TicketPrice = 25m;

        private static async Task<(int ReservationId, int UserId)> SeedHeldReservationAsync(DateTime? heldUntil = null)
        {
            await PaymentTestDb.EnsureReadyAsync();
            await using var db = PaymentTestDb.Create();

            var user = new User { Email = $"{Guid.NewGuid():N}@test.com", FullName = "Buyer", PasswordHash = "x" };
            var venue = new Venue { Name = "Test Venue", City = "Beirut" };
            venue.Seats.Add(new Seat { Row = "A", Number = 1 });
            db.Users.Add(user);
            db.Venues.Add(venue);
            await db.SaveChangesAsync();

            var ev = new Event
            {
                Title = "Test Event",
                StartsAt = DateTime.UtcNow.AddDays(30),
                TicketPrice = TicketPrice,
                VenueId = venue.Id,
                OrganizerId = user.Id
            };
            db.Events.Add(ev);
            await db.SaveChangesAsync();

            var reservation = new Reservation
            {
                EventId = ev.Id,
                SeatId = venue.Seats[0].Id,
                UserId = user.Id,
                Status = ReservationStatus.Held,
                HeldUntil = heldUntil ?? DateTime.UtcNow.AddMinutes(10)
            };
            db.Reservations.Add(reservation);
            await db.SaveChangesAsync();

            return (reservation.Id, user.Id);
        }

        private static Mock<IPaymentGateway> GatewayThatReturns(bool succeeds)
        {
            var gateway = new Mock<IPaymentGateway>();
            gateway.Setup(g => g.ChargeAsync(It.IsAny<decimal>(), It.IsAny<string>()))
                   .ReturnsAsync(new GatewayResult(succeeds, "ref_test"));
            return gateway;
        }

        private static async Task<ReservationStatus> GetStatusAsync(int reservationId)
        {
            await using var db = PaymentTestDb.Create();
            return await db.Reservations.AsNoTracking()
                .Where(r => r.Id == reservationId)
                .Select(r => r.Status)
                .SingleAsync();
        }

        [Fact]
        public async Task Successful_payment_confirms_the_reservation_and_queues_one_email()
        {
            var (reservationId, userId) = await SeedHeldReservationAsync();
            var gateway = GatewayThatReturns(true);
            var queue = new Mock<INotificationQueue>();

            await using var db = PaymentTestDb.Create();
            var service = new PaymentService(db, gateway.Object, queue.Object);

            var (result, payment) = await service.PayAsync(reservationId, new PayRequest("tok_success"), userId);

            Assert.Equal(ServiceResult.Success, result);
            Assert.Equal("Confirmed", payment!.ReservationStatus);
            Assert.Equal(TicketPrice, payment.Amount);
            Assert.Equal(ReservationStatus.Confirmed, await GetStatusAsync(reservationId));
            queue.Verify(q => q.QueueBookingConfirmation(reservationId), Times.Once);
        }

        [Fact]
        public async Task Declined_payment_cancels_the_reservation_and_sends_no_email()
        {
            var (reservationId, userId) = await SeedHeldReservationAsync();
            var gateway = GatewayThatReturns(false);
            var queue = new Mock<INotificationQueue>();

            await using var db = PaymentTestDb.Create();
            var service = new PaymentService(db, gateway.Object, queue.Object);

            var (result, payment) = await service.PayAsync(reservationId, new PayRequest("tok_fail"), userId);

            Assert.Equal(ServiceResult.PaymentFailed, result);
            Assert.Equal("Failed", payment!.PaymentStatus);
            Assert.Equal(ReservationStatus.Cancelled, await GetStatusAsync(reservationId));
            queue.Verify(q => q.QueueBookingConfirmation(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task Expired_hold_is_not_charged_and_is_marked_expired()
        {
            var (reservationId, userId) = await SeedHeldReservationAsync(DateTime.UtcNow.AddMinutes(-1));
            var gateway = GatewayThatReturns(true);
            var queue = new Mock<INotificationQueue>();

            await using var db = PaymentTestDb.Create();
            var service = new PaymentService(db, gateway.Object, queue.Object);

            var (result, _) = await service.PayAsync(reservationId, new PayRequest("tok_success"), userId);

            Assert.Equal(ServiceResult.Expired, result);
            Assert.Equal(ReservationStatus.Expired, await GetStatusAsync(reservationId));
            gateway.Verify(g => g.ChargeAsync(It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Paying_someone_elses_reservation_returns_not_found()
        {
            var (reservationId, ownerId) = await SeedHeldReservationAsync();
            var gateway = GatewayThatReturns(true);
            var queue = new Mock<INotificationQueue>();

            await using var db = PaymentTestDb.Create();
            var service = new PaymentService(db, gateway.Object, queue.Object);

            var (result, _) = await service.PayAsync(reservationId, new PayRequest("tok_success"), ownerId + 1);

            Assert.Equal(ServiceResult.NotFound, result);
            Assert.Equal(ReservationStatus.Held, await GetStatusAsync(reservationId));
        }

        [Fact]
        public async Task Simultaneous_payments_for_one_reservation_only_succeed_once()
        {
            const int attempts = 5;
            var (reservationId, userId) = await SeedHeldReservationAsync();
            var gateway = GatewayThatReturns(true);
            var queue = new Mock<INotificationQueue>();

            var gate = new TaskCompletionSource();
            var tasks = Enumerable.Range(0, attempts).Select(_ => Task.Run(async () =>
            {
                await gate.Task;
                await using var db = PaymentTestDb.Create();   // own DbContext per request
                var service = new PaymentService(db, gateway.Object, queue.Object);
                return await service.PayAsync(reservationId, new PayRequest("tok_success"), userId);
            })).ToList();

            gate.SetResult();
            var results = await Task.WhenAll(tasks);

            Assert.Equal(1, results.Count(r => r.Result == ServiceResult.Success));
            Assert.Equal(attempts - 1, results.Count(r => r.Result == ServiceResult.Conflict));

            await using var check = PaymentTestDb.Create();
            Assert.Equal(1, await check.Payments.CountAsync(p => p.ReservationId == reservationId));
            Assert.Equal(ReservationStatus.Confirmed, await GetStatusAsync(reservationId));
            queue.Verify(q => q.QueueBookingConfirmation(reservationId), Times.Once);
        }
    }
}
