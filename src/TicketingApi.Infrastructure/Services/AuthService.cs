using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TicketingApi.Application.Auth;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Auth;
using TicketingApi.Infrastructure.Data;

namespace TicketingApi.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly ITokenService _tokens;
        private readonly JwtSettings _settings;

        public AuthService(AppDbContext db, ITokenService tokens, IOptions<JwtSettings> options)
        {
            _db = db;
            _tokens = tokens;
            _settings = options.Value;
        }

        public async Task<AuthResponse?> RegisterAsync(RegisterRequest request)
        {
            var email = request.Email.Trim().ToLowerInvariant();

            if (await _db.Users.AnyAsync(u => u.Email == email))
                return null;

            var user = new User
            {
                Email = email,
                FullName = request.FullName.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = UserRole.Customer
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return await IssueAsync(user);
        }

        public async Task<AuthResponse?> LoginAsync(LoginRequest request)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return null;

            return await IssueAsync(user);
        }

        public async Task<AuthResponse?> RefreshAsync(string refreshToken)
        {
            var hash = Hash(refreshToken);
            var stored = await _db.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == hash);

            if (stored is null || !stored.IsActive)
                return null;

            stored.RevokedAt = DateTime.UtcNow; // rotation: the old token is used up
            return await IssueAsync(stored.User); // saves the revoke and the new token together
        }

        public async Task LogoutAsync(string refreshToken)
        {
            var hash = Hash(refreshToken);
            var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);

            if (stored is null || stored.RevokedAt is not null)
                return;

            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        private async Task<AuthResponse> IssueAsync(User user)
        {
            var (accessToken, expires) = _tokens.CreateToken(user);

            var rawRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            _db.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = Hash(rawRefreshToken),
                ExpiresAt = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpiryDays)
            });
            await _db.SaveChangesAsync();

            return new AuthResponse(accessToken, expires, rawRefreshToken, user.Email, user.Role.ToString());
        }

        private static string Hash(string token) =>
            Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
