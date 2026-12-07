using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation.TestHelper;
using TicketingApi.Application.Auth;
using TicketingApi.Application.Events;
using Xunit;

namespace TicketingApi.Tests
{
    public class ValidatorTests
    {
        private static CreateEventRequest ValidEvent() =>
            new("Jazz Night", null, DateTime.UtcNow.AddDays(10), 20m, 1);

        [Fact]
        public void Valid_event_passes()
        {
            var result = new CreateEventRequestValidator().TestValidate(ValidEvent());
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Event_in_the_past_fails()
        {
            var request = ValidEvent() with { StartsAt = DateTime.UtcNow.AddDays(-1) };
            new CreateEventRequestValidator().TestValidate(request)
                .ShouldHaveValidationErrorFor(x => x.StartsAt);
        }

        [Fact]
        public void Negative_price_fails()
        {
            var request = ValidEvent() with { TicketPrice = -1m };
            new CreateEventRequestValidator().TestValidate(request)
                .ShouldHaveValidationErrorFor(x => x.TicketPrice);
        }

        [Fact]
        public void Empty_title_fails()
        {
            var request = ValidEvent() with { Title = "" };
            new CreateEventRequestValidator().TestValidate(request)
                .ShouldHaveValidationErrorFor(x => x.Title);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        public void Invalid_email_fails_registration(string email)
        {
            var request = new RegisterRequest(email, "Password123", "Test User");
            new RegisterRequestValidator().TestValidate(request)
                .ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Fact]
        public void Short_password_fails_registration()
        {
            var request = new RegisterRequest("a@test.com", "short", "Test User");
            new RegisterRequestValidator().TestValidate(request)
                .ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void Valid_registration_passes()
        {
            var request = new RegisterRequest("a@test.com", "Password123", "Test User");
            new RegisterRequestValidator().TestValidate(request)
                .ShouldNotHaveAnyValidationErrors();
        }
    }
}
