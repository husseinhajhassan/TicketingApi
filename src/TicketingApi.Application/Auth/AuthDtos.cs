using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Auth
{
    public record RegisterRequest(string Email, string Password, string FullName);
    public record LoginRequest(string Email, string Password);
    public record RefreshRequest(string RefreshToken);
    public record AuthResponse(string Token, DateTime ExpiresAt, string RefreshToken, string Email, string Role);

}
