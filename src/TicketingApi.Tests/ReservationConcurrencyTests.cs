using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Application.Common;
using TicketingApi.Application.Reservations;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;
using TicketingApi.Infrastructure.Services;
using Xunit;

namespace TicketingApi.Tests
{
    public class ReservationConcurrencyTests
    {
        // A separate database, so your real TicketingDb is never touched.
        private const string ConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=TicketingDb_Tests;Trusted_Connection=True;TrustServerCertificate=True;";

        private static AppDbContext CreateDb() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

        [Fact]
        public async Task Only_one_of_many_simultaneous_requests_gets_the_seat()
        {
            const int contenders = 20;

            // Arrange: fresh database built from your real migrations, with one seat and one event.
            int eventId, seatId;
            var userIds = new List<int>();
            await using (var db = CreateDb())
            {
                await db.Database.EnsureDeletedAsync();
                await db.Database.MigrateAsync();

                for (var i = 0; i < contenders; i++)
                    db.Users.Add(new User { Email = $"user{i}@test.com", FullName = $"User {i}", PasswordHash = "x" });

                var venue = new Venue { Name = "Test Venue", City = "Beirut" };
                venue.Seats.Add(new Seat { Row = "A", Number = 1 });
                db.Venues.Add(venue);
                await db.SaveChangesAsync();

                userIds.AddRange(db.Users.Select(u => u.Id));

                var ev = new Event
                {
                    Title = "Race Test",
                    StartsAt = DateTime.UtcNow.AddDays(30),
                    TicketPrice = 10,
                    VenueId = venue.Id,
                    OrganizerId = userIds[0]
                };
                db.Events.Add(ev);
                await db.SaveChangesAsync();

                eventId = ev.Id;
                seatId = venue.Seats[0].Id;
            }

            // Act: every task waits at the gate, then all are released together.
            var gate = new TaskCompletionSource();
            var tasks = userIds.Select(userId => Task.Run(async () =>
            {
                await gate.Task;
                await using var db = CreateDb();            // each request gets its own DbContext
                var service = new ReservationService(db);
                return await service.ReserveAsync(new CreateReservationRequest(eventId, seatId), userId);
            })).ToList();

            gate.SetResult();
            var results = await Task.WhenAll(tasks);

            // Assert: exactly one winner, everyone else told the seat is taken.
            Assert.Equal(1, results.Count(r => r.Result == ServiceResult.Success));
            Assert.Equal(contenders - 1, results.Count(r => r.Result == ServiceResult.Conflict));

            await using var check = CreateDb();
            Assert.Equal(1, await check.Reservations.CountAsync(r => r.Status == ReservationStatus.Held));
        }
    }
}
