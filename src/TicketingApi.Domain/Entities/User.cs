using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Domain.Entities
{
    public enum UserRole { Customer = 0, Organizer = 1, Admin = 2 }

    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Customer;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

}
