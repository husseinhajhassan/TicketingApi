using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using TicketingApi.Application.Common;
using TicketingApi.Application.Events;

namespace TicketingApi.Infrastructure.Services
{
    public class CachedEventService : IEventService
    {
        private const string VersionKey = "events:version";

        private static readonly DistributedCacheEntryOptions ListOptions = new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
        };

        private readonly IEventService _inner;
        private readonly IDistributedCache _cache;
        private readonly ILogger<CachedEventService> _logger;

        public CachedEventService(IEventService inner, IDistributedCache cache, ILogger<CachedEventService> logger)
        {
            _inner = inner;
            _cache = cache;
            _logger = logger;
        }

        public async Task<PagedResult<EventDto>> GetAsync(EventQuery q)
        {
            string? key = null;
            try
            {
                var version = await GetVersionAsync();
                var page = Math.Max(q.Page, 1);
                var pageSize = Math.Clamp(q.PageSize, 1, 50);
                key = $"events:list:{version}:{q.Search?.Trim().ToLowerInvariant()}|{q.VenueId}|{q.From:O}|{q.To:O}|{page}|{pageSize}";

                var cached = await _cache.GetStringAsync(key);
                if (cached is not null)
                {
                    var hit = JsonSerializer.Deserialize<PagedResult<EventDto>>(cached);
                    if (hit is not null) return hit;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cache read failed, using the database");
                key = null;
            }

            var result = await _inner.GetAsync(q);

            if (key is not null)
            {
                try { await _cache.SetStringAsync(key, JsonSerializer.Serialize(result), ListOptions); }
                catch (Exception ex) { _logger.LogWarning(ex, "Cache write failed"); }
            }

            return result;
        }

        public Task<EventDto?> GetByIdAsync(int id) => _inner.GetByIdAsync(id);

        public async Task<EventDto?> CreateAsync(CreateEventRequest request, int organizerId)
        {
            var created = await _inner.CreateAsync(request, organizerId);
            if (created is not null) await InvalidateAsync();
            return created;
        }

        public async Task<ServiceResult> UpdateAsync(int id, UpdateEventRequest request, int userId, bool isAdmin)
        {
            var result = await _inner.UpdateAsync(id, request, userId, isAdmin);
            if (result == ServiceResult.Success) await InvalidateAsync();
            return result;
        }

        public async Task<ServiceResult> DeleteAsync(int id, int userId, bool isAdmin)
        {
            var result = await _inner.DeleteAsync(id, userId, isAdmin);
            if (result == ServiceResult.Success) await InvalidateAsync();
            return result;
        }

        private async Task<string> GetVersionAsync()
        {
            var version = await _cache.GetStringAsync(VersionKey);
            if (version is null)
            {
                version = Guid.NewGuid().ToString("N");
                await _cache.SetStringAsync(VersionKey, version);
            }
            return version;
        }

        private async Task InvalidateAsync()
        {
            try { await _cache.SetStringAsync(VersionKey, Guid.NewGuid().ToString("N")); }
            catch (Exception ex) { _logger.LogWarning(ex, "Cache invalidation failed"); }
        }
    }
}
