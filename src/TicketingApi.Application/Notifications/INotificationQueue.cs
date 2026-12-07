using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Notifications
{
    public interface INotificationQueue
    {
        void QueueBookingConfirmation(int reservationId);
    }
}
