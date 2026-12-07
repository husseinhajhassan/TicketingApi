using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Notifications
{
    public interface IEmailSender
    {
        Task SendAsync(string to, string subject, string body);
    }
}
