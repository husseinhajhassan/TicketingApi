using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Logging;
using TicketingApi.Application.Notifications;

namespace TicketingApi.Infrastructure.Notifications
{
    // Mock: writes the email to the log instead of sending it. Swap for an SMTP or SendGrid class later.
    public class LoggingEmailSender : IEmailSender
    {
        private readonly ILogger<LoggingEmailSender> _logger;

        public LoggingEmailSender(ILogger<LoggingEmailSender> logger) => _logger = logger;

        public Task SendAsync(string to, string subject, string body)
        {
            _logger.LogInformation("EMAIL to {To} | {Subject} | {Body}", to, subject, body);
            return Task.CompletedTask;
        }
    }
}
