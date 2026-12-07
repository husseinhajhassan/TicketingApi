using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TicketingApi.Application.Common;
using TicketingApi.Application.Events;
using TicketingApi.Infrastructure.Services;
using Xunit;

namespace TicketingApi.Tests
{
    public class CachedEventServiceTests
    {
        private static Mock<IEventService> CreateInner()
        {
            var inner = new Mock<IEventService>();
            inner.Setup(i => i.GetAsync(It.IsAny<EventQuery>()))
                 .ReturnsAsync(new PagedResult<EventDto>(new List<EventDto>(), 1, 10, 0));
            inner.Setup(i => i.CreateAsync(It.IsAny<CreateEventRequest>(), It.IsAny<int>()))
                 .ReturnsAsync(new EventDto(1, "Title", null, DateTime.UtcNow, 10m, 1, "Venue"));
            return inner;
        }

        private static CachedEventService CreateService(IEventService inner, IDistributedCache? cache = null) =>
            new(inner,
                cache ?? new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
                NullLogger<CachedEventService>.Instance);

        [Fact]
        public async Task Same_query_twice_hits_the_database_once()
        {
            var inner = CreateInner();
            var service = CreateService(inner.Object);
            var query = new EventQuery("jazz", null, null, null);

            await service.GetAsync(query);
            await service.GetAsync(query);

            inner.Verify(i => i.GetAsync(It.IsAny<EventQuery>()), Times.Once);
        }

        [Fact]
        public async Task Different_queries_are_cached_separately()
        {
            var inner = CreateInner();
            var service = CreateService(inner.Object);

            await service.GetAsync(new EventQuery("jazz", null, null, null));
            await service.GetAsync(new EventQuery("rock", null, null, null));

            inner.Verify(i => i.GetAsync(It.IsAny<EventQuery>()), Times.Exactly(2));
        }

        [Fact]
        public async Task Creating_an_event_invalidates_the_cached_list()
        {
            var inner = CreateInner();
            var service = CreateService(inner.Object);
            var query = new EventQuery(null, null, null, null);

            await service.GetAsync(query);                                   // fills the cache
            await service.CreateAsync(
                new CreateEventRequest("New", null, DateTime.UtcNow.AddDays(5), 10m, 1), organizerId: 1);
            await service.GetAsync(query);                                   // must go back to the database

            inner.Verify(i => i.GetAsync(It.IsAny<EventQuery>()), Times.Exactly(2));
        }

        [Fact]
        public async Task Falls_back_to_the_database_when_the_cache_is_down()
        {
            var inner = CreateInner();
            var brokenCache = new Mock<IDistributedCache>();
            brokenCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                       .ThrowsAsync(new InvalidOperationException("redis is down"));
            var service = CreateService(inner.Object, brokenCache.Object);

            var result = await service.GetAsync(new EventQuery(null, null, null, null));

            Assert.NotNull(result);
            inner.Verify(i => i.GetAsync(It.IsAny<EventQuery>()), Times.Once);
        }
    }
}
