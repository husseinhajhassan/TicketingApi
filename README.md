# Ticketing API

An event ticketing and seat booking REST API built with ASP.NET Core (.NET 10), EF Core and SQL Server.
Users browse events, hold a seat for 10 minutes, then pay (mock gateway) to confirm it.

## Features
- JWT authentication with refresh token rotation (refresh tokens stored hashed)
- Roles: Customer, Organizer, Admin, with ownership rules (organizers edit only their own events)
- Events with search, filtering and pagination
- Seat generation per venue
- Seat reservation with a 10-minute hold, payment and cancellation
- Double-booking protection, proven by a concurrency test
- FluentValidation and a global exception handler (ProblemDetails responses)
- Background jobs (Hangfire): expire stale holds every minute, queue confirmation emails, clean up old refresh tokens
- Redis caching for the event list (60 second TTL, version-key invalidation) and rate limiting on auth and booking endpoints

## Tech stack
ASP.NET Core Web API, EF Core, SQL Server, FluentValidation, BCrypt, JWT Bearer, xUnit

## Architecture
Layered solution under `src/`:
- **Domain**: entities, no dependencies
- **Application**: DTOs, interfaces, validators
- **Infrastructure**: EF Core, services, auth, payment gateway
- **Api**: controllers, middleware, configuration

## Design decisions
- **Double-booking:** a filtered unique index on `(EventId, SeatId)` for `Held` and `Confirmed` reservations. The service inserts and lets the database reject the loser, instead of check-then-insert, which has a race condition. A test fires 20 simultaneous requests at one seat and expects exactly one winner.
- **Expired holds:** stale holds are marked `Expired` before a new reservation is inserted.
- **Concurrent updates:** `RowVersion` on `Reservation` stops a double payment or a pay-during-expiry from both succeeding.
- **Refresh tokens:** single-use and rotated. Only a SHA-256 hash is stored.
- **Authorization:** ownership checks live in the service layer, not the controllers.
- **Payments:** `IPaymentGateway` is an interface, so the mock can be replaced by a real provider. Token `tok_success` succeeds and any other token is declined.
- **Background jobs:** Hangfire stores jobs in SQL Server. Emails are queued after the payment commits, so a slow or failing email never blocks or breaks a payment. The expiry job is one bulk UPDATE, and `RowVersion` makes a concurrent payment fail safely instead of confirming an expired hold.
- **Caching:** the event list is cached in Redis through a decorator around `EventService`. Keys include a version that changes on every create, update or delete, so stale entries are never read and simply expire. If Redis is unavailable, requests fall back to the database.
- **Rate limiting:** built-in ASP.NET Core fixed-window limiters, per IP for auth endpoints and per user for booking.

## Running locally
Requirements: .NET 10 SDK, SQL Server LocalDB (comes with Visual Studio).

1. Clone the repo.
2. Set the JWT signing key (at least 32 characters) with User Secrets:
   ```
   dotnet user-secrets set "Jwt:Key" "your-long-random-key-here" --project src/TicketingApi.Api
   ```
3. Create the database:
   ```
   dotnet ef database update --project src/TicketingApi.Infrastructure --startup-project src/TicketingApi.Api
   ```
4. Run the API and open `/openapi/v1.json`, or use `src/TicketingApi.Api/TicketingApi.Api.http`.
5. In Development, the Hangfire dashboard is at `/hangfire`. It shows the recurring jobs and the background jobs that have run.
6. Start Redis with: docker run -d --name ticketing-redis -p 6379:6379 redis:7.

New users register as Customers. To create an organizer, update the role in the database:
```sql
UPDATE Users SET Role = 'Organizer' WHERE Email = 'you@example.com';
```

## Endpoints
| Method | Route | Access |
|---|---|---|
| POST | `/api/auth/register`, `/login`, `/refresh`, `/logout` | Public |
| GET | `/api/venues` | Public |
| POST | `/api/venues` | Organizer, Admin |
| GET | `/api/venues/{id}/seats` | Public |
| POST | `/api/venues/{id}/seats/generate` | Organizer, Admin |
| GET | `/api/events` (search, venueId, from, to, page, pageSize), `/api/events/{id}` | Public |
| POST, PUT, DELETE | `/api/events`, `/api/events/{id}` | Organizer (own events), Admin |
| POST | `/api/reservations` | Logged in |
| GET | `/api/reservations/my` | Logged in |
| DELETE | `/api/reservations/{id}` | Owner |
| POST | `/api/reservations/{id}/pay` | Owner |

## Tests
```
dotnet test
```
- Unit tests: validators, JWT creation, Redis cache wrapper (Moq)
- Database tests against LocalDB (built from the real migrations): payment flow, plus concurrency tests for double-booking a seat and double-paying a reservation
- HTTP integration tests (`WebApplicationFactory`): auth, roles, ownership rules, cache invalidation and the full reserve, pay and email flow, using the real middleware pipeline

## Roadmap
- [x] Background jobs (Hangfire): expire old holds, confirmation emails
- [x] Redis caching and rate limiting
- [ ] Serilog logging
- [x] More unit and integration tests
- [ ] Docker and docker-compose
- [ ] GitHub Actions CI
- [ ] Azure deployment, with a live link here