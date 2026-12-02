using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace TicketingApi.Application.Auth
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.Password).MinimumLength(8).MaximumLength(100);
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        }
    }

}
