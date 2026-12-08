using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using TicketingApi.Application.Notifications;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Tests
{
    public class ApiFactory : WebApplicationFactory<Program>
    {
        private const string ConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=TicketingDb_ApiTests;Trusted_Connection=True;TrustServerCertificate=True;";

        // Tests can check that a confirmation email was queued.
        public Mock<INotificationQueue> Notifications { get; } = new();

        public ApiFactory()
        {
            // Environment variables are read before Program.cs runs, so Program sees these values.
            System.Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
            System.Environment.SetEnvironmentVariable("Jwt__Key", "integration-test-key-that-is-at-least-32-characters");
            System.Environment.SetEnvironmentVariable("RateLimiting__AuthPermitLimit", "10000");
            System.Environment.SetEnvironmentVariable("RateLimiting__BookingPermitLimit", "10000");

            // Build a fresh database from the real migrations (this also starts the host).
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureDeleted();
            db.Database.Migrate();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDistributedCache>();
                services.AddDistributedMemoryCache();           // in-memory instead of Redis

                services.RemoveAll<INotificationQueue>();
                services.AddSingleton(Notifications.Object);    // mock instead of Hangfire
            });
        }
    }
}
