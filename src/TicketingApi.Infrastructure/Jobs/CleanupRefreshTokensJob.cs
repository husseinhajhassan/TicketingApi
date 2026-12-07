using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Jobs
{
    public class CleanupRefreshTokensJob
    {
        private readonly AppDbContext _db;

        public CleanupRefreshTokensJob(AppDbContext db) => _db = db;

        public async Task RunAsync()
        {
            var cutoff = DateTime.UtcNow.AddDays(-30);

            await _db.RefreshTokens
                .Where(t => t.ExpiresAt < cutoff || (t.RevokedAt != null && t.RevokedAt < cutoff))
                .ExecuteDeleteAsync();
        }
    }
}
