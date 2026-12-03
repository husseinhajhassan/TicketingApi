using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace TicketingApi.Application.Events
{
    public class UpdateEventRequestValidator : AbstractValidator<UpdateEventRequest>
    {
        public UpdateEventRequestValidator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.StartsAt).GreaterThan(DateTime.UtcNow)
                .WithMessage("Event must start in the future.");
            RuleFor(x => x.TicketPrice).GreaterThanOrEqualTo(0);
        }
    }
}
