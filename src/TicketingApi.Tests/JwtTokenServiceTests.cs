using System;
using System.Collections.Generic;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using TicketingApi.Domain.Entities;
using TicketingApi.Infrastructure.Auth;
using Xunit;

namespace TicketingApi.Tests
{
    public class JwtTokenServiceTests
    {
        private static JwtTokenService CreateService() => new(Options.Create(new JwtSettings
        {
            Key = "unit-test-key-that-is-at-least-32-characters-long",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpiryMinutes = 15
        }));

        [Fact]
        public void Token_contains_user_id_email_role_issuer_and_audience()
        {
            var user = new User { Id = 42, Email = "a@test.com", Role = UserRole.Organizer };

            var (token, _) = CreateService().CreateToken(user);

            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            Assert.Equal("42", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
            Assert.Equal("a@test.com", jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value);
            Assert.Equal("Organizer", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
            Assert.Equal("TestIssuer", jwt.Issuer);
            Assert.Contains("TestAudience", jwt.Audiences);
        }

        [Fact]
        public void Token_expires_after_the_configured_time()
        {
            var user = new User { Id = 1, Email = "a@test.com" };

            var (_, expiresAt) = CreateService().CreateToken(user);

            Assert.InRange(expiresAt, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
        }
    }
}
