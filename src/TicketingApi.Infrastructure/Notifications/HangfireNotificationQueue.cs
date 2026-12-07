using System;
using System.Collections.Generic;
using System.Text;
using Hangfire;
using TicketingApi.Application.Notifications;
using TicketingApi.Infrastructure.Jobs;

namespace TicketingApi.Infrastructure.Notifications
{
    public class HangfireNotificationQueue : INotificationQueue
    {
        private readonly IBackgroundJobClient _client;

        public HangfireNotificationQueue(IBackgroundJobClient client) => _client = client;

        public void QueueBookingConfirmation(int reservationId) =>
            _client.Enqueue<BookingConfirmationJob>(j => j.SendAsync(reservationId));
    }
}
