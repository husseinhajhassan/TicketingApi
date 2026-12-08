using System;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TicketingApi.Application.Auth;
using TicketingApi.Application.Common;
using TicketingApi.Application.Events;
using TicketingApi.Application.Payments;
using TicketingApi.Application.Reservations;
using TicketingApi.Application.Seats;
using TicketingApi.Application.Venues;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Data;
using Xunit;

namespace TicketingApi.Tests
{
    public class ApiIntegrationTests : IClassFixture<ApiFactory>
    {
        private readonly ApiFactory _factory;

        public ApiIntegrationTests(ApiFactory factory) => _factory = factory;

        // ---------- helpers ----------

        private HttpClient ClientFor(AuthResponse? auth = null)
        {
            var client = _factory.CreateClient();
            if (auth is not null)
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
            return client;
        }

        private async Task<AuthResponse> CreateUserAsync(UserRole role = UserRole.Customer)
        {
            var client = ClientFor();
            var email = $"{Guid.NewGuid():N}@test.com";

            var register = await client.PostAsJsonAsync("/api/auth/register",
                new RegisterRequest(email, "Password123", "Test User"));
            register.EnsureSuccessStatusCode();

            if (role != UserRole.Customer)
            {
                // New users are always Customers, so promote directly in the database.
                using var scope = _factory.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Users.Where(u => u.Email == email)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.Role, role));
            }

            // Log in after promoting, because the role is stored inside the token.
            var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123"));
            login.EnsureSuccessStatusCode();
            return (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
        }

        private static CreateEventRequest NewEvent(int venueId, string? title = null) =>
            new(title ?? "Test Event", null, DateTime.UtcNow.AddDays(30), 25m, venueId);

        private async Task<(int EventId, int SeatId, int VenueId, HttpClient Organizer)> CreateEventWithSeatAsync()
        {
            var organizer = ClientFor(await CreateUserAsync(UserRole.Organizer));

            var venueResponse = await organizer.PostAsJsonAsync("/api/venues", new CreateVenueRequest("Test Venue", "Beirut"));
            var venue = (await venueResponse.Content.ReadFromJsonAsync<VenueDto>())!;

            (await organizer.PostAsJsonAsync($"/api/venues/{venue.Id}/seats/generate",
                new GenerateSeatsRequest(1, 2))).EnsureSuccessStatusCode();

            var eventResponse = await organizer.PostAsJsonAsync("/api/events", NewEvent(venue.Id));
            eventResponse.EnsureSuccessStatusCode();
            var ev = (await eventResponse.Content.ReadFromJsonAsync<EventDto>())!;

            var seats = (await organizer.GetFromJsonAsync<List<SeatDto>>($"/api/venues/{venue.Id}/seats"))!;
            return (ev.Id, seats[0].Id, venue.Id, organizer);
        }

        // ---------- auth ----------

        [Fact]
        public async Task Registering_the_same_email_twice_returns_409()
        {
            var client = ClientFor();
            var request = new RegisterRequest($"{Guid.NewGuid():N}@test.com", "Password123", "Test User");

            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/register", request)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/register", request)).StatusCode);
        }

        [Fact]
        public async Task Login_with_the_wrong_password_returns_401()
        {
            var client = ClientFor();
            var email = $"{Guid.NewGuid():N}@test.com";
            await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Password123", "Test User"));

            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPassword"));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task A_refresh_token_can_only_be_used_once()
        {
            var auth = await CreateUserAsync();
            var client = ClientFor();

            var first = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
            var second = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        }

        // ---------- events and ownership ----------

        [Fact]
        public async Task Creating_an_event_needs_the_organizer_role()
        {
            var organizer = ClientFor(await CreateUserAsync(UserRole.Organizer));
            var venue = (await (await organizer.PostAsJsonAsync("/api/venues", new CreateVenueRequest("V", "Beirut")))
                .Content.ReadFromJsonAsync<VenueDto>())!;

            var anonymous = await ClientFor().PostAsJsonAsync("/api/events", NewEvent(venue.Id));
            var customer = await ClientFor(await CreateUserAsync()).PostAsJsonAsync("/api/events", NewEvent(venue.Id));
            var allowed = await organizer.PostAsJsonAsync("/api/events", NewEvent(venue.Id));

            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, customer.StatusCode);
            Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        }

        [Fact]
        public async Task Another_organizer_cannot_update_my_event_but_I_can()
        {
            var (eventId, _, _, owner) = await CreateEventWithSeatAsync();
            var other = ClientFor(await CreateUserAsync(UserRole.Organizer));
            var update = new UpdateEventRequest("Renamed", null, DateTime.UtcNow.AddDays(40), 30m);

            var byOther = await other.PutAsJsonAsync($"/api/events/{eventId}", update);
            var byOwner = await owner.PutAsJsonAsync($"/api/events/{eventId}", update);

            Assert.Equal(HttpStatusCode.Forbidden, byOther.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, byOwner.StatusCode);

            var fetched = await owner.GetFromJsonAsync<EventDto>($"/api/events/{eventId}");
            Assert.Equal("Renamed", fetched!.Title);
        }

        [Fact]
        public async Task Updating_an_event_refreshes_the_cached_list()
        {
            var organizer = ClientFor(await CreateUserAsync(UserRole.Organizer));
            var venue = (await (await organizer.PostAsJsonAsync("/api/venues", new CreateVenueRequest("V", "Beirut")))
                .Content.ReadFromJsonAsync<VenueDto>())!;
            var oldTitle = $"Before-{Guid.NewGuid():N}";
            var created = (await (await organizer.PostAsJsonAsync("/api/events", NewEvent(venue.Id, oldTitle)))
                .Content.ReadFromJsonAsync<EventDto>())!;

            var before = await organizer.GetFromJsonAsync<PagedResult<EventDto>>($"/api/events?search={oldTitle}");
            Assert.Equal(1, before!.TotalCount);                                  // now cached

            await organizer.PutAsJsonAsync($"/api/events/{created.Id}",
                new UpdateEventRequest($"After-{Guid.NewGuid():N}", null, DateTime.UtcNow.AddDays(40), 30m));

            var after = await organizer.GetFromJsonAsync<PagedResult<EventDto>>($"/api/events?search={oldTitle}");
            Assert.Equal(0, after!.TotalCount);                                   // stale entry was not served
        }

        [Fact]
        public async Task Invalid_venue_returns_400()
        {
            var organizer = ClientFor(await CreateUserAsync(UserRole.Organizer));

            var response = await organizer.PostAsJsonAsync("/api/venues", new CreateVenueRequest("", "Beirut"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        // ---------- booking flow ----------

        [Fact]
        public async Task Full_booking_flow_reserve_conflict_pay_and_email()
        {
            var (eventId, seatId, _, _) = await CreateEventWithSeatAsync();
            var customer1 = ClientFor(await CreateUserAsync());
            var customer2 = ClientFor(await CreateUserAsync());
            var request = new CreateReservationRequest(eventId, seatId);

            var reserve1 = await customer1.PostAsJsonAsync("/api/reservations", request);
            var reserve2 = await customer2.PostAsJsonAsync("/api/reservations", request);

            Assert.Equal(HttpStatusCode.Created, reserve1.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, reserve2.StatusCode);          // seat already held

            var reservation = (await reserve1.Content.ReadFromJsonAsync<ReservationDto>())!;
            var pay = await customer1.PostAsJsonAsync($"/api/reservations/{reservation.Id}/pay", new PayRequest("tok_success"));

            Assert.Equal(HttpStatusCode.OK, pay.StatusCode);
            _factory.Notifications.Verify(q => q.QueueBookingConfirmation(reservation.Id), Times.Once);

            var mine = await customer1.GetFromJsonAsync<List<ReservationDto>>("/api/reservations/my");
            Assert.Equal("Confirmed", mine!.Single(r => r.Id == reservation.Id).Status);

            // Confirmed seats stay blocked.
            var late = await customer2.PostAsJsonAsync("/api/reservations", request);
            Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        }

        [Fact]
        public async Task Declined_payment_returns_402_and_frees_the_seat()
        {
            var (eventId, seatId, _, _) = await CreateEventWithSeatAsync();
            var customer1 = ClientFor(await CreateUserAsync());
            var customer2 = ClientFor(await CreateUserAsync());
            var request = new CreateReservationRequest(eventId, seatId);

            var reservation = (await (await customer1.PostAsJsonAsync("/api/reservations", request))
                .Content.ReadFromJsonAsync<ReservationDto>())!;

            var pay = await customer1.PostAsJsonAsync($"/api/reservations/{reservation.Id}/pay", new PayRequest("tok_fail"));
            Assert.Equal(HttpStatusCode.PaymentRequired, pay.StatusCode);

            var retry = await customer2.PostAsJsonAsync("/api/reservations", request);
            Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
        }

        [Fact]
        public async Task Reserving_without_a_token_returns_401()
        {
            var response = await ClientFor().PostAsJsonAsync("/api/reservations", new CreateReservationRequest(1, 1));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
