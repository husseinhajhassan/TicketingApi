using System;
using System.Collections.Generic;
using System.Text;

namespace TicketingApi.Application.Auth
{
    public interface IAuthService
    {
        Task<AuthResponse?> RegisterAsync(RegisterRequest request); // null if email already used
        Task<AuthResponse?> LoginAsync(LoginRequest request);       // null if credentials are wrong
        Task<AuthResponse?> RefreshAsync(string refreshToken);      // null if invalid, expired or revoked
        Task LogoutAsync(string refreshToken);

    }

}
